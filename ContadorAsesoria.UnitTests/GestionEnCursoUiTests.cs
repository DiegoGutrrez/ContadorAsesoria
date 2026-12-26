using ContadorAsesoria.Model;
using ContadorAsesoria.Windows;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using Xunit;
using Xunit.Abstractions;
using Application = System.Windows.Application;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Ventana de la gestión en curso: tamaños, colores, posición y cierre. Y el aspecto de los avisos.</summary>
    [Collection("Gestión en curso")]
    public sealed class GestionEnCursoUiTests : PruebaDeInterfaz
    {
        public GestionEnCursoUiTests(ITestOutputHelper salida) : base(salida) { }

        private static Gestion Transportes(DateTime inicio, string empresa = "Transportes Iglesias", string tipo = "IVA trimestral") => new()
        {
            Usuario = "prueba",
            Empresa = new Empresa { Nombre = empresa, NIF = "B00000018" },
            Tipo = new Tipo { Nombre = tipo },
            FechaInicio = inicio
        };

        private static GestionEnCurso Abrir(Gestion gestion, TimeSpan contado)
        {
            var pendiente = GestionPendiente.Crear(gestion);
            pendiente.Registrar(contado, null, DateTime.Now);
            var ventana = new GestionEnCurso(pendiente, Screen.PrimaryScreen!) { ShowActivated = false, ShowInTaskbar = false };
            ventana.Show();
            Esperar(() => ventana.IsLoaded);
            return ventana;
        }

        private static Color Fondo(GestionEnCurso ventana) =>
            ((SolidColorBrush)((ContentControl)ventana.FindName("Tarjeta")).Background).Color;

        private MainWindow Preparar(Action<Configuration.Configuration>? cambios = null)
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar(cambios);
            return AbrirVentana(1280, 800);
        }

        [Theory]
        [InlineData(0, "pequeña")]
        [InlineData(1, "mediana")]
        [InlineData(2, "grande")]
        public void Azul_contando_y_ambar_en_pausa(int tamaño, string nombre) => EnHiloDeInterfaz(() =>
        {
            Preparar(c => c.tamaño_gestion_en_curso = tamaño);
            var ventana = Abrir(Transportes(DateTime.Now.AddMinutes(-50)), new TimeSpan(0, 42, 17));
            Assert.Equal(Color.FromRgb(0x10, 0x6E, 0xBE), Fondo(ventana));
            Assert.StartsWith("0:42 1", TextoDe(Campo<TextBlock>(ventana, "timerText")));
            Assert.False(ventana.Topmost);
            Capturar(ventana, $"40_{nombre}");

            Invocar(ventana, "PausarReanudar_Click", null, null);
            Assert.Equal(Color.FromRgb(0xFF, 0xC2, 0x47), Fondo(ventana));
            Capturar(ventana, $"41_{nombre}_pausa");
            Invocar(ventana, "PausarReanudar_Click", null, null);
            Assert.Equal(Color.FromRgb(0x10, 0x6E, 0xBE), Fondo(ventana));
            Assert.Single(Campo<Gestion>(ventana, "_gestionActual").Pausas);

            Invocar(ventana, "Aplicacion_SessionEnding", null, null);
            ventana.Close();
            ventana = Abrir(Transportes(DateTime.Now.AddDays(-1), "Comunidad de propietarios de la avenida de la Constitución número 114", "Declaración de operaciones con terceras personas"),
                new TimeSpan(27, 5, 9));
            Assert.StartsWith("27:05 ", TextoDe(Campo<TextBlock>(ventana, "timerText")));
            Capturar(ventana, $"42_{nombre}_nombre_largo");
        });

        [Fact]
        public void Flotante_en_cada_esquina_y_si_no_en_el_centro() => EnHiloDeInterfaz(() =>
        {
            var principal = Preparar(c => c.ventana_flotante = true);
            var zona = SystemParameters.WorkArea;
            for (int posicion = 0; posicion < 6; posicion++)
            {
                Global.GlobalConfiguration.posicion_gestion_en_curso = posicion;
                var ventana = Abrir(Transportes(DateTime.Now), TimeSpan.Zero);
                Assert.True(ventana.Topmost);
                double izquierda = (posicion % 3) switch { 0 => zona.Left, 1 => zona.Left + (zona.Width - ventana.ActualWidth) / 2, _ => zona.Right - ventana.ActualWidth };
                double arriba = posicion < 3 ? zona.Top : zona.Bottom - ventana.ActualHeight;
                Assert.Equal(izquierda, ventana.Left, 1.0);
                Assert.Equal(arriba, ventana.Top, 1.0);
                Invocar(ventana, "Aplicacion_SessionEnding", null, null);
                ventana.Close();
            }

            Global.GlobalConfiguration.ventana_flotante = false;
            var centrada = Abrir(Transportes(DateTime.Now), TimeSpan.Zero);
            Assert.False(centrada.Topmost);
            Assert.Equal(principal.Left + principal.ActualWidth / 2, centrada.Left + centrada.ActualWidth / 2, 1.0);
            Assert.Equal(principal.Top + principal.ActualHeight / 2, centrada.Top + centrada.ActualHeight / 2, 1.0);
        });

        [Fact]
        public void Al_cerrarla_se_guarda_se_descarta_o_sigue() => EnHiloDeInterfaz(() =>
        {
            var principal = Preparar();
            var inicio = Campo<Views.MainView>(principal, "mainView");
            string[] antes = File.ReadAllLines(Resultados);

            GestionEnCurso Continuar()
            {
                var pendiente = GestionPendiente.Crear(Transportes(DateTime.Now.AddMinutes(-10)));
                pendiente.Registrar(TimeSpan.FromMinutes(5), null, DateTime.Now);
                inicio.ContinuarGestion(pendiente);
                return Application.Current.Windows.OfType<GestionEnCurso>().Single();
            }

            var ventana = Continuar();
            Contestar(ventana.Close, "CancelarBtn_Click", "43_cerrar");
            Assert.True(ventana.IsVisible);
            Assert.False(principal.IsVisible);
            Contestar(ventana.Close, "NoBtn_Click");
            Assert.True(principal.IsVisible);
            Assert.Empty(Application.Current.Windows.OfType<GestionEnCurso>());
            Assert.Equal(antes, File.ReadAllLines(Resultados));

            ventana = Continuar();
            Contestar(ventana.Close, "SiBtn_Click");
            Assert.True(principal.IsVisible);
            Assert.Equal(antes.Length + 1, File.ReadAllLines(Resultados).Length);
            Assert.Empty(Directory.GetFileSystemEntries(GestionPendiente.Carpeta));
        });

        [Fact]
        public void Textos_de_los_avisos() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            var hoy = DateTime.Today;
            string Texto(Window aviso, string nombre) => ((TextBlock)aviso.FindName(nombre)).Text;
            void Mostrar(Window aviso, string captura)
            {
                aviso.WindowStartupLocation = WindowStartupLocation.Manual;
                (aviso.Left, aviso.ShowActivated) = (-20000, false);
                aviso.Show();
                Capturar(aviso, captura);
                aviso.Close();
            }

            var gestion = Transportes(hoy.AddHours(12).AddMinutes(26));
            var ausencia = new AvisoAusencia(gestion, new Ausencia(hoy.AddHours(13).AddMinutes(8), hoy.AddHours(13).AddMinutes(33),
                TimeSpan.FromMinutes(25), TimeSpan.FromMinutes(42), TimeSpan.FromMinutes(67)));
            Assert.Equal("El equipo ha estado 25 minutos sin usar. ¿Se cuentan?", Texto(ausencia, "TituloText"));
            Assert.Equal("Transportes Iglesias, de 13:08 a 13:33.\nSi finaliza, se guarda hasta las 13:08.", Texto(ausencia, "DetalleText"));
            Mostrar(ausencia, "44_ausencia");

            using var pendiente = GestionPendiente.Crear(gestion);
            pendiente.Registrar(TimeSpan.FromMinutes(42), null, hoy.AddHours(13).AddMinutes(8));
            var recuperar = new RecuperarGestion(pendiente);
            Assert.Equal("Transportes Iglesias, IVA trimestral.\nContados 42 minutos, desde las 12:26.", Texto(recuperar, "DetalleText"));
            Mostrar(recuperar, "45_recuperar");

            // De un día para otro se dice cuáles.
            ausencia = new AvisoAusencia(gestion, new Ausencia(new DateTime(2026, 12, 21, 18, 5, 0), new DateTime(2026, 12, 22, 8, 30, 0),
                new TimeSpan(14, 25, 0), TimeSpan.Zero, TimeSpan.Zero));
            Assert.Contains("14 horas y 25 minutos", Texto(ausencia, "TituloText"));
            Assert.Contains("del 21 dic, 18:05 al 22 dic, 8:30", Texto(ausencia, "DetalleText"));
            Mostrar(ausencia, "46_ausencia_dos_dias");
        });
    }
}
