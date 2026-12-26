using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public sealed class GestionTests : IDisposable
    {
        private readonly string _carpeta = Directory.CreateTempSubdirectory("contador").FullName;
        private string Ruta => Path.Combine(_carpeta, "resultados.txt");

        public void Dispose() => Directory.Delete(_carpeta, recursive: true);

        private const string ConPausa =
            "ana\t1\tUno SL\tB1\tFiscal\tSI\t01-02-2025 09:00:00\t01-02-2025 10:00:00\t00:50:00\tnota\t01-02-2025 09:10:00 - 01-02-2025 09:20:00";
        private const string SinPausa =
            "ana\t2\tDos SL\tB2\tLaboral\tNO\t02-02-2025 09:00:00\t02-02-2025 10:00:00\t00:59:59\t";
        private const string Ilegible = "ana\t3\tlinea a medias";
        private const string Ultima =
            "ana\t4\tUno SL\tB1\tFiscal\tNO\t03-02-2025 09:00:00\t03-02-2025 09:30:00\t00:30:00\tfin";

        private void Escribir(params string[] lineas) =>
            File.WriteAllLines(Ruta, new[] { Gestion.Cabecera }.Concat(lineas), new UTF8Encoding(true));

        private string[] Contenido() => File.ReadAllLines(Ruta);

        private List<Gestion> Leer() => Gestion.Leer(Ruta, out _);

        [Fact]
        public void Modificar_solo_cambia_su_linea_y_conserva_las_pausas()
        {
            Escribir(ConPausa, SinPausa, Ilegible, Ultima);

            var editada = Leer()[1].CopiarParaEditar();
            editada.Comentario = "cambiado";
            editada.GuardarCambios(Ruta);

            Assert.Equal(new[] { Gestion.Cabecera, ConPausa, SinPausa + "cambiado", Ilegible, Ultima }, Contenido());
        }

        [Fact]
        public void Modificar_una_gestion_con_pausas_no_las_pierde()
        {
            Escribir(ConPausa);

            var editada = Leer()[0].CopiarParaEditar();
            editada.Cobrar = false;
            editada.GuardarCambios(Ruta);

            Assert.Equal(ConPausa.Replace("\tSI\t", "\tNO\t"), Contenido()[1]);
        }

        [Fact]
        public void Eliminar_quita_solo_esa_gestion()
        {
            Escribir(ConPausa, SinPausa, Ilegible, Ultima);
            Leer()[1].Eliminar(Ruta);
            Assert.Equal(new[] { Gestion.Cabecera, ConPausa, Ilegible, Ultima }, Contenido());
        }

        [Fact]
        public void Si_la_gestion_ya_no_esta_no_se_toca_el_archivo()
        {
            Escribir(ConPausa, SinPausa);
            var gestion = Leer()[0];
            Escribir(SinPausa);
            var antes = File.ReadAllBytes(Ruta);

            Assert.Throws<InvalidOperationException>(() => gestion.Eliminar(Ruta));
            Assert.Throws<InvalidOperationException>(() => gestion.CopiarParaEditar().GuardarCambios(Ruta));
            Assert.Equal(antes, File.ReadAllBytes(Ruta));
        }

        [Fact]
        public void Si_el_archivo_esta_bloqueado_no_se_pierde_nada()
        {
            Escribir(ConPausa);
            var antes = File.ReadAllBytes(Ruta);

            using (new FileStream(Ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.ThrowsAny<Exception>(() => Leer()[0].Eliminar(Ruta));

            Assert.Equal(antes, File.ReadAllBytes(Ruta));
            Assert.False(File.Exists(Ruta + ".tmp"));
        }

        [Fact]
        public void Agregar_crea_el_archivo_y_numera_a_partir_del_mayor()
        {
            var nueva = new Gestion { Usuario = "ana", FechaInicio = DateTime.Today, FechaFin = DateTime.Today, TiempoTotal = "00:00:00" };
            nueva.Agregar(Ruta);
            Assert.Equal("1", Leer().Single().Id);

            Escribir(Ultima.Replace("\t4\t", "\t40000\t"), SinPausa);
            nueva.Agregar(Ruta);
            Assert.Equal("40001", Leer().Last().Id);
        }

        [Fact]
        public void Tabuladores_y_saltos_en_un_campo_no_rompen_el_archivo()
        {
            var nueva = new Gestion { Comentario = "a\tb\r\nc", FechaInicio = DateTime.Today, FechaFin = DateTime.Today };
            nueva.Agregar(Ruta);
            Assert.Equal("a b c", Leer().Single().Comentario);
        }

        [Fact]
        public void Recupera_la_primera_gestion_pegada_a_la_cabecera()
        {
            File.WriteAllText(Ruta, Gestion.Cabecera + ConPausa + Environment.NewLine + SinPausa + Environment.NewLine, new UTF8Encoding(true));
            Assert.Equal(2, Leer().Count);

            Leer()[0].CopiarParaEditar().GuardarCambios(Ruta);
            Assert.Equal(new[] { Gestion.Cabecera, ConPausa, SinPausa }, Contenido());
        }

        [Fact]
        public void Recientes_van_de_la_ultima_a_la_primera()
        {
            Escribir(ConPausa, SinPausa, Ilegible, Ultima);
            Assert.Equal(new[] { "4", "2" }, Gestion.LeerRecientes(Ruta, 2).Select(g => g.Id));
            Assert.Equal(3, Gestion.LeerRecientes(Ruta, 10).Count);
        }

        [Fact]
        public void Guarda_una_copia_de_la_version_anterior()
        {
            Escribir(ConPausa, SinPausa);
            Leer()[0].Eliminar(Ruta);
            Assert.Equal(3, File.ReadAllLines(Ruta + ".bak").Length);
        }

        [Theory]
        [InlineData(ConPausa, "09:00:00", "10:00:00", "00:50:00")]  // sin cambios
        [InlineData(ConPausa, "09:00:00", "11:00:00", "01:50:00")]  // se alarga: la pausa sigue descontada
        [InlineData(ConPausa, "09:15:00", "10:00:00", "00:40:00")]  // solo cuenta la parte de pausa que queda dentro
        [InlineData(ConPausa, "09:30:00", "10:00:00", "00:30:00")]  // la pausa queda fuera
        [InlineData(SinPausa, "09:00:00", "09:30:00", "00:30:00")]  // un segundo de diferencia no es una pausa
        public void Cambiar_fechas_descuenta_las_pausas(string linea, string inicio, string fin, string esperado)
        {
            Assert.True(Gestion.TryParse(linea, out var g));
            g.CambiarTiempos(g.FechaInicio.Date + TimeSpan.Parse(inicio), g.FechaFin.Date + TimeSpan.Parse(fin), g.Pausas);
            Assert.Equal(esperado, g.TiempoTotal);
        }

        [Fact]
        public void Cambiar_fechas_respeta_pausas_que_borro_una_version_anterior()
        {
            string sinColumnaDePausa = string.Join('\t', ConPausa.Split('\t').Take(10));
            Assert.True(Gestion.TryParse(sinColumnaDePausa, out var g));
            g.CambiarTiempos(g.FechaInicio, g.FechaFin.AddHours(1), g.Pausas);
            Assert.Equal("01:50:00", g.TiempoTotal);
        }

        private static readonly DateTime Dia = new DateTime(2025, 2, 1);

        /// <summary>"09:10-09:20 09:30-09:40"</summary>
        private static List<Pausa> Pausas(string texto) => texto.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('-'))
            .Select(p => new Pausa { FechaInicio = Dia + TimeSpan.Parse(p[0]), FechaFin = Dia + TimeSpan.Parse(p[1]) })
            .ToList();

        [Theory]
        [InlineData("", "01:00:00")]                         // se quita
        [InlineData("09:10-09:15", "00:55:00")]              // se acorta
        [InlineData("09:10-09:20 09:30-09:45", "00:35:00")]  // se añade otra
        public void Cambiar_las_pausas_recalcula_el_tiempo_y_se_guarda(string pausas, string esperado)
        {
            Escribir(ConPausa, SinPausa);
            var g = Leer()[0].CopiarParaEditar();
            g.CambiarTiempos(g.FechaInicio, g.FechaFin, Pausas(pausas));
            g.GuardarCambios(Ruta);

            var guardada = Leer()[0];
            Assert.Equal(esperado, guardada.TiempoTotal);
            Assert.True(guardada.TieneEstosTiempos(Dia.AddHours(9), Dia.AddHours(10), Pausas(pausas)));
            Assert.Equal(SinPausa, Contenido()[2]);
        }

        [Fact]
        public void Una_gestion_nueva_calcula_su_tiempo()
        {
            var g = new Gestion { Usuario = "ana", Empresa = new Empresa { Nombre = "Uno SL", NIF = "B1" }, Tipo = new Tipo { Nombre = "Fiscal" } };
            g.CambiarTiempos(Dia.AddHours(9), Dia.AddHours(11), Pausas("09:30-10:00"));
            g.Agregar(Ruta);
            Assert.Equal("ana\t1\tUno SL\tB1\tFiscal\tNO\t01-02-2025 09:00:00\t01-02-2025 11:00:00\t01:30:00\t\t01-02-2025 09:30:00 - 01-02-2025 10:00:00", Contenido()[1]);
        }

        [Theory]
        [InlineData("09:00", "10:00", "09:00-09:20 09:20-10:00", null)]
        [InlineData("09:00", "09:00", "", null)]
        [InlineData("10:00", "09:00", "", "anterior")]
        [InlineData("09:00", "10:00", "09:20-09:10", "termina antes")]
        [InlineData("09:00", "10:00", "08:50-09:10", "fuera")]
        [InlineData("09:00", "10:00", "09:50-10:10", "fuera")]
        [InlineData("09:00", "10:00", "09:30-09:40 09:10-09:31", "se solapa")]
        public void Detecta_tiempos_incoherentes(string inicio, string fin, string pausas, string? error)
        {
            string? resultado = Gestion.ErrorDeTiempos(Dia + TimeSpan.Parse(inicio), Dia + TimeSpan.Parse(fin), Pausas(pausas));
            if (error == null)
                Assert.Null(resultado);
            else
                Assert.Contains(error, resultado);
        }

        [Fact]
        public void Tiempos_de_mas_de_un_dia()
        {
            Assert.Equal("25:00:05", Gestion.FormatearTiempo(new TimeSpan(25, 0, 5)));
            Assert.Equal(new TimeSpan(25, 0, 5), Gestion.ParsearTiempo("25:00:05"));
            Assert.Null(Gestion.ParsearTiempo("x"));
        }
    }
}
