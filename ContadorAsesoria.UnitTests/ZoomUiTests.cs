using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Windows.Utils;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using Xunit;
using Xunit.Abstractions;
using ComboBox = System.Windows.Controls.ComboBox;
using RadioButton = System.Windows.Controls.RadioButton;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Tamaño de la interfaz con Ctrl + y Ctrl -.</summary>
    [Collection("Gestión en curso")]
    public sealed class ZoomUiTests : PruebaDeInterfaz
    {
        public ZoomUiTests(ITestOutputHelper salida) : base(salida) { }

        private void Probar(Action<MainWindow> prueba, string inicial = "100") => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar(c => (c.fontsize, c.ventana_flotante, c.posicion_gestion_en_curso, c.tamaño_gestion_en_curso) = (inicial, true, 5, 1));
            var ventana = AbrirVentana(1280, 800);
            try
            {
                prueba(ventana);
                ventana.Close();
            }
            finally
            {
                Zoom.Aplicar(100);
            }
        });

        private static string Guardado() =>
            Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Archivos.RutaConfiguracion)).Value<string>("fontsize")!;

        private static double EscalaDe(MainWindow ventana) => ((ScaleTransform)((Grid)ventana.Content).LayoutTransform).ScaleX;

        [Fact]
        public void Con_las_teclas_cambia_y_se_guarda() => Probar(ventana =>
        {
            Assert.True(Zoom.Atender(Key.OemPlus, ModifierKeys.Control));
            Assert.Equal((110, "110", 1.1), (Zoom.Porcentaje, Guardado(), EscalaDe(ventana)));
            Assert.True(Zoom.Atender(Key.Add, ModifierKeys.Control | ModifierKeys.Shift));
            Assert.Equal((125, "125"), (Zoom.Porcentaje, Guardado()));
            Assert.True(Zoom.Atender(Key.Subtract, ModifierKeys.Control));
            Assert.True(Zoom.Atender(Key.OemMinus, ModifierKeys.Control));
            Assert.True(Zoom.Atender(Key.OemMinus, ModifierKeys.Control));
            Assert.Equal((90, "90", 0.9), (Zoom.Porcentaje, Guardado(), EscalaDe(ventana)));
            Assert.True(Zoom.Atender(Key.D0, ModifierKeys.Control));
            Assert.Equal((100, "100"), (Zoom.Porcentaje, Guardado()));

            // Sin Ctrl se escribe, y con AltGr (Ctrl + Alt) también.
            Assert.False(Zoom.Atender(Key.OemPlus, ModifierKeys.None));
            Assert.False(Zoom.Atender(Key.OemPlus, ModifierKeys.Control | ModifierKeys.Alt));
            Assert.False(Zoom.Atender(Key.A, ModifierKeys.Control));
            Assert.Equal(100, Zoom.Porcentaje);

            for (int i = 0; i < 20; i++) Zoom.Aumentar();
            Assert.Equal(200, Zoom.Porcentaje);
            for (int i = 0; i < 20; i++) Zoom.Reducir();
            Assert.Equal(70, Zoom.Porcentaje);
        });

        [Theory]
        [InlineData("125", 125)]
        [InlineData("900", 200)]
        [InlineData("105", 105)]
        public void Al_abrir_se_aplica_el_guardado(string guardado, int esperado) => Probar(ventana =>
        {
            Assert.Equal(esperado, Zoom.Porcentaje);
            Assert.Equal(esperado / 100.0, EscalaDe(ventana));
            Assert.Equal(guardado, Guardado());
        }, guardado);

        [Fact]
        public void Inicio_se_ajusta_y_las_listas_desplegables_tambien_crecen() => Probar(ventana =>
        {
            var inicio = Campo<Views.MainView>(ventana, "mainView");
            var pagina = (ScrollViewer)inicio.FindName("PageScrollViewer");
            foreach (int nivel in new[] { 80, 110, 125, 150, 200 })
            {
                Zoom.Aplicar(nivel);
                Vaciar();
                double maximo = SystemParameters.WorkArea.Height - 40;
                Assert.True(ventana.ActualHeight <= maximo + 1, $"{nivel}: {ventana.ActualHeight}");
                if (ventana.ActualHeight < maximo - 1)
                    Assert.Equal(pagina.ExtentHeight, pagina.ViewportHeight, 2.0);
                Assert.Equal(0, pagina.ScrollableWidth);
                Capturar(ventana, $"z_inicio_{nivel}");
            }

            foreach (var (seccion, nombre) in new[] { ("GestionesMenuItem", "gestiones"), ("SeguimientoMenuItem", "seguimiento"), ("ConfiguracionMenuItem", "configuracion"), ("DatosMenuItem", "datos") })
            {
                ((RadioButton)((Grid)ventana.Content).Children.OfType<Header>().Single().FindName(seccion)).IsChecked = true;
                (ventana.Width, ventana.Height) = (1280, 860);
                Zoom.Aplicar(150);
                Vaciar();
                Capturar(ventana, "z_" + nombre + "_150");
                if (nombre != "gestiones")
                    continue;

                var filtro = (ComboBox)((FrameworkElement)Actual(ventana)).FindName("FiltroPeriodoCB");
                filtro.IsDropDownOpen = true;
                Vaciar();
                var opcion = (FrameworkElement)filtro.ItemContainerGenerator.ContainerFromIndex(0);
                double alto = (opcion.PointToScreen(new Point(0, opcion.ActualHeight)) - opcion.PointToScreen(new Point(0, 0))).Y;
                double caja = (filtro.PointToScreen(new Point(0, filtro.ActualHeight)) - filtro.PointToScreen(new Point(0, 0))).Y;
                Assert.Equal(caja / filtro.ActualHeight, alto / opcion.ActualHeight, 0.05);
                filtro.IsDropDownOpen = false;
            }
        });

        [Fact]
        public void Inicio_se_ensancha_para_verse_en_una_fila() => Probar(ventana =>
        {
            var inicio = Campo<Views.MainView>(ventana, "mainView");
            var columnas = (PanelFlexible)inicio.FindName("ColumnasPanel");
            var configuracion = (RadioButton)((Grid)ventana.Content).Children.OfType<Header>().Single().FindName("ConfiguracionMenuItem");
            var volver = (RadioButton)((Grid)ventana.Content).Children.OfType<Header>().Single().FindName("InicioMenuItem");
            bool EnUnaFila() => columnas.Children.Cast<UIElement>().All(c => c.TranslatePoint(new Point(0, 0), columnas).Y == 0);

            // Desde la propia pantalla y, como hace el usuario, desde Configuración.
            foreach (int nivel in new[] { 110, 125, 150, 175, 200, 70 })
            {
                Zoom.Aplicar(nivel);
                Vaciar();
                Assert.True(EnUnaFila(), $"{nivel}: {ventana.ActualWidth}");
                Assert.True(ventana.ActualWidth <= SystemParameters.WorkArea.Width);
            }
            Assert.Equal(1280, ventana.ActualWidth, 1.0);

            // Con menos, las columnas caben estrechándose y la ventana no cambia.
            configuracion.IsChecked = true;
            Zoom.Aplicar(175);
            Vaciar();
            volver.IsChecked = true;
            Vaciar();
            Assert.True(EnUnaFila());
            Assert.True(ventana.ActualWidth > 1500);

            // Al reducir vuelve al ancho de antes, salvo que el usuario haya elegido otro.
            Zoom.Aplicar(100);
            Vaciar();
            Assert.Equal(1280, ventana.ActualWidth, 1.0);
            ventana.Width = 1400;
            Zoom.Aplicar(110);
            Vaciar();
            Assert.Equal(1400, ventana.ActualWidth, 1.0);
        });

        private static UIElement Actual(MainWindow ventana) => ((Grid)ventana.Content).Children.Cast<UIElement>().Single(x => x is not Header);

        [Fact]
        public void En_configuracion_se_ve_y_se_cambia() => Probar(ventana =>
        {
            ((RadioButton)((Grid)ventana.Content).Children.OfType<Header>().Single().FindName("ConfiguracionMenuItem")).IsChecked = true;
            var vista = Assert.IsType<ConfiguracionUserControl>(Actual(ventana));
            var texto = (TextBlock)vista.FindName("zoomText");
            Assert.Equal("100 %", texto.Text);
            Invocar(vista, "aumentarBtn_Click", null, null);
            Assert.Equal(("110 %", "110"), (texto.Text, Guardado()));
            Assert.Equal(715, ventana.MinWidth, 1.0);

            // No cuenta como un cambio pendiente de guardar.
            Assert.False(((System.Windows.Controls.Button)vista.FindName("guardarBtn")).IsEnabled);
            Zoom.Aplicar(200);
            Assert.False(((System.Windows.Controls.Button)vista.FindName("aumentarBtn")).IsEnabled);
        });

        [Fact]
        public void La_ventana_flotante_crece_desde_su_esquina() => Probar(ventana =>
        {
            var pendiente = GestionPendiente.Crear(new Gestion
            {
                Usuario = "prueba", Empresa = new Empresa { Nombre = "Transportes Iglesias", NIF = "B1" }, Tipo = new Tipo { Nombre = "Renta" }, FechaInicio = DateTime.Now
            });
            var flotante = new GestionEnCurso(pendiente, Screen.PrimaryScreen!) { ShowActivated = false, ShowInTaskbar = false };
            flotante.Show();
            Esperar(() => flotante.IsLoaded);
            double derecha = flotante.Left + flotante.ActualWidth, abajo = flotante.Top + flotante.ActualHeight, ancho = flotante.ActualWidth;
            Zoom.Aplicar(150);
            Vaciar();
            Assert.Equal(440 * 1.5 + 48, flotante.ActualWidth, 1.0);
            Assert.Equal(derecha, flotante.Left + flotante.ActualWidth, 1.5);
            Assert.Equal(abajo, flotante.Top + flotante.ActualHeight, 1.5);
            Capturar(flotante, "z_flotante_150");
            Invocar(flotante, "Aplicacion_SessionEnding", null, null);
            flotante.Close();
        });
    }
}
