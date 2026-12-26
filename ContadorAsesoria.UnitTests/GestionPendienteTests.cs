using ContadorAsesoria.Model;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    // La carpeta de gestiones en curso es común a todo el proceso: estas pruebas no van en paralelo.
    [Collection("Gestión en curso")]
    public sealed class GestionPendienteTests : IDisposable
    {
        private static readonly DateTime Nueve = new DateTime(2025, 2, 3, 9, 0, 0);

        private readonly string _carpetaAnterior = GestionPendiente.Carpeta;
        private readonly string _carpeta = Directory.CreateTempSubdirectory("contador").FullName;

        public GestionPendienteTests() => GestionPendiente.Carpeta = _carpeta;

        public void Dispose()
        {
            GestionPendiente.Carpeta = _carpetaAnterior;
            Directory.Delete(_carpeta, recursive: true);
        }

        private static GestionPendiente Crear() => GestionPendiente.Crear(new Gestion
        {
            Usuario = "ana",
            Empresa = new Empresa { Nombre = "Uno SL", NIF = "B1" },
            Tipo = new Tipo { Nombre = "Fiscal" },
            Cobrar = true,
            Comentario = "nota\tcon tabulador",
            FechaInicio = Nueve
        });

        private static GestionPendiente Recuperar() => Assert.Single(GestionPendiente.BuscarAbandonadas());

        [Fact]
        public void Solo_se_ofrece_cuando_el_programa_que_la_abrio_ya_no_esta()
        {
            var viva = Crear();
            Assert.Empty(GestionPendiente.BuscarAbandonadas());

            viva.Dispose();
            using var recuperada = Recuperar();
            Assert.Equal("ana", recuperada.Gestion.Usuario);
            Assert.Equal("Uno SL", recuperada.Gestion.Empresa.Nombre);
            Assert.Equal("B1", recuperada.Gestion.Empresa.NIF);
            Assert.Equal("Fiscal", recuperada.Gestion.Tipo.Nombre);
            Assert.True(recuperada.Gestion.Cobrar);
            Assert.Equal("nota con tabulador", recuperada.Gestion.Comentario);
            Assert.Equal(Nueve, recuperada.Gestion.FechaInicio);

            // Mientras se pregunta por ella, otra ventana del programa no la ofrece también.
            Assert.Empty(GestionPendiente.BuscarAbandonadas());
        }

        [Fact]
        public void Tras_un_apagon_el_bloqueo_que_queda_en_disco_no_estorba()
        {
            Crear().Dispose();
            File.WriteAllText(Assert.Single(Directory.GetFiles(_carpeta, "*.txt")) + ".lock", "");
            Recuperar().Dispose();
        }

        [Fact]
        public void Guardar_la_termina_en_el_ultimo_registro()
        {
            var g = Crear();
            g.Registrar(TimeSpan.FromMinutes(59), null, Nueve.AddMinutes(59));
            g.Registrar(TimeSpan.FromMinutes(60), null, Nueve.AddMinutes(60));
            g.Dispose();

            using var recuperada = Recuperar();
            var terminada = recuperada.Terminar();
            Assert.Equal(Nueve.AddHours(1), terminada.FechaFin);
            Assert.Equal("01:00:00", terminada.TiempoTotal);
            Assert.Empty(terminada.Pausas);
        }

        [Fact]
        public void Continuar_no_cuenta_el_tiempo_con_el_programa_cerrado_ni_tras_varios_cortes()
        {
            var g = Crear();
            g.Registrar(TimeSpan.FromMinutes(30), null, Nueve.AddMinutes(30));
            g.Dispose();

            var segunda = Recuperar();
            segunda.Continuar(Nueve.AddHours(2));
            segunda.Registrar(TimeSpan.FromMinutes(40), null, Nueve.AddHours(2).AddMinutes(10));
            segunda.Dispose();

            var tercera = Recuperar();
            Assert.Equal(TimeSpan.FromMinutes(40), tercera.Contado);
            tercera.Continuar(Nueve.AddHours(5));
            tercera.Dispose();

            using var cuarta = Recuperar();
            Assert.Null(cuarta.EnPausaDesde);
            Assert.Equal(
                new[] { (Nueve.AddMinutes(30), Nueve.AddHours(2)), (Nueve.AddHours(2).AddMinutes(10), Nueve.AddHours(5)) },
                cuarta.Terminar().Pausas.Select(p => (p.FechaInicio, p.FechaFin)));
        }

        [Fact]
        public void En_pausa_sigue_en_pausa_al_continuar()
        {
            var g = Crear();
            g.Registrar(TimeSpan.FromMinutes(20), Nueve.AddMinutes(20), Nueve.AddMinutes(45));
            g.Dispose();

            using var recuperada = Recuperar();
            recuperada.Continuar(Nueve.AddHours(3));
            Assert.Equal(Nueve.AddMinutes(20), recuperada.EnPausaDesde);
            Assert.Equal(TimeSpan.FromMinutes(20), recuperada.Contado);
            Assert.Empty(recuperada.Gestion.Pausas);
        }

        [Fact]
        public void En_pausa_se_guarda_con_la_pausa_cerrada()
        {
            var g = Crear();
            g.Registrar(TimeSpan.FromMinutes(20), Nueve.AddMinutes(20), Nueve.AddMinutes(45));
            g.Dispose();

            using var recuperada = Recuperar();
            var terminada = recuperada.Terminar();
            var pausa = Assert.Single(terminada.Pausas);
            Assert.Equal((Nueve.AddMinutes(20), Nueve.AddMinutes(45)), (pausa.FechaInicio, pausa.FechaFin));
            Assert.Equal(Nueve.AddMinutes(45), terminada.FechaFin);
            Assert.Equal("00:20:00", terminada.TiempoTotal);
        }

        [Theory]
        [InlineData(true)]   // el archivo ha quedado a medias
        [InlineData(false)]  // el archivo ha desaparecido
        public void Si_el_ultimo_registro_se_estropea_se_usa_la_copia_anterior(bool aMedias)
        {
            var g = Crear();
            g.Registrar(TimeSpan.FromMinutes(1), null, Nueve.AddMinutes(1));
            g.Registrar(TimeSpan.FromMinutes(2), null, Nueve.AddMinutes(2));
            g.Dispose();

            string ruta = Assert.Single(Directory.GetFiles(_carpeta, "*.txt"));
            if (aMedias)
                File.WriteAllBytes(ruta, new byte[200]);
            else
                File.Delete(ruta);

            using var recuperada = Recuperar();
            Assert.Equal(TimeSpan.FromMinutes(1), recuperada.Contado);
        }

        [Fact]
        public void Un_registro_ilegible_se_ignora_sin_borrarlo()
        {
            string ruta = Path.Combine(_carpeta, "roto.txt");
            File.WriteAllText(ruta, "nada que ver");
            Assert.Empty(GestionPendiente.BuscarAbandonadas());
            Assert.True(File.Exists(ruta));
        }

        [Fact]
        public void Borrar_no_deja_rastro_ni_vuelve_a_escribir()
        {
            var g = Crear();
            g.Registrar(TimeSpan.FromMinutes(1), null, Nueve.AddMinutes(1));
            g.Borrar();
            g.Registrar(TimeSpan.FromMinutes(2), null, Nueve.AddMinutes(2));
            Assert.Empty(Directory.GetFileSystemEntries(_carpeta));
        }
    }
}
