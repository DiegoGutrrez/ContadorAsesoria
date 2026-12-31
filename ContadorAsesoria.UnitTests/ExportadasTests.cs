using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public sealed class ExportadasTests : IDisposable
    {
        private static readonly DateTime Ayer = new(2026, 12, 30, 18, 5, 0);

        private readonly string _carpeta = Directory.CreateTempSubdirectory("contador").FullName;
        private string Ruta => Path.Combine(_carpeta, "resultados.txt");
        private string Registro => Path.Combine(_carpeta, "resultados.exportadas.txt");

        public ExportadasTests() => File.WriteAllLines(Ruta, new[] { Gestion.Cabecera, Linea(1), Linea(2), Linea(3) }, new UTF8Encoding(true));

        public void Dispose() => Directory.Delete(_carpeta, recursive: true);

        private static string Linea(int id, string dia = "22") =>
            $"ana\t{id}\tPeñalver SL\tB1\tFiscal\tSI\t{dia}-12-2026 09:00:00\t{dia}-12-2026 10:00:00\t01:00:00\tnota";

        private List<Gestion> Leer() => Gestion.Leer(Ruta, out _);

        private string[] SinExportar() => Exportadas.SinExportar(Ruta, Leer()).Select(g => g.Id).ToArray();

        [Fact]
        public void Solo_quedan_las_que_no_se_han_exportado()
        {
            Assert.Equal(new[] { "1", "2", "3" }, SinExportar());

            Exportadas.Anotar(Ruta, Leer().Take(2), Ayer);

            Assert.Equal(new[] { "3" }, SinExportar());
            Assert.Equal(Ayer, Exportadas.Fecha(Ruta, Leer()[0]));
            Assert.Null(Exportadas.Fecha(Ruta, Leer()[2]));
        }

        [Fact]
        public void Al_exportar_otra_vez_no_se_repite_en_el_registro()
        {
            Exportadas.Anotar(Ruta, Leer(), Ayer);
            Exportadas.Anotar(Ruta, Leer().Take(1), Ayer.AddDays(1));

            Assert.Equal(new[] { "1\t31-12-2026 18:05:00", "2\t30-12-2026 18:05:00", "3\t30-12-2026 18:05:00" }, File.ReadAllLines(Registro));
            Assert.Equal(Ayer.AddDays(1), Exportadas.Fecha(Ruta, Leer()[0]));
        }

        [Fact]
        public void Una_exportada_lo_sigue_estando_al_modificarla()
        {
            Exportadas.Anotar(Ruta, Leer().Take(1), Ayer);

            foreach (var gestion in Leer().Take(2))
            {
                gestion.Comentario = "cambiada";
                gestion.GuardarCambios(Ruta);
            }

            Assert.Equal(new[] { "2", "3" }, SinExportar());
            Assert.Equal(Ayer, Exportadas.Fecha(Ruta, Leer()[0]));
        }

        [Fact]
        public void Una_nueva_con_el_id_de_una_eliminada_no_cuenta_como_exportada()
        {
            Exportadas.Anotar(Ruta, Leer(), Ayer);
            Leer()[2].Eliminar(Ruta);
            Assert.True(Gestion.TryParse(Linea(0, dia: "23"), out Gestion nueva));

            nueva.Agregar(Ruta);

            Assert.Equal("3", nueva.Id);
            Assert.Equal(new[] { "3" }, SinExportar());
        }

        [Fact]
        public void Ignora_las_lineas_que_no_entiende()
        {
            Exportadas.Anotar(Ruta, Leer().Take(1), Ayer);
            File.AppendAllLines(Registro, new[] { "", "2", "3\t31-02-2026 10:00:00" });

            Assert.Equal(new[] { "2", "3" }, SinExportar());
        }
    }
}
