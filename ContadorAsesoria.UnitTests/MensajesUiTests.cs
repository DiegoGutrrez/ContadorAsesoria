using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Windows.Utils;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using Xunit;
using Xunit.Abstractions;
using Path = System.IO.Path;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Errores y preguntas: en ventana, junto al campo y en la franja de Gestiones.</summary>
    [Collection("Gestión en curso")]
    public sealed class MensajesUiTests : PruebaDeInterfaz
    {
        public MensajesUiTests(ITestOutputHelper salida) : base(salida) { }

        private void Probar(Action<MainWindow> prueba, Action? preparar = null) => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            preparar?.Invoke();
            Configurar();
            var ventana = AbrirVentana(1280, 900);
            prueba(ventana);
            ventana.Close();
        });

        private static T Ir<T>(MainWindow ventana, string seccion) where T : class
        {
            var fondo = (Grid)ventana.Content;
            ((RadioButton)fondo.Children.OfType<Header>().Single().FindName(seccion)).IsChecked = true;
            (ventana.Width, ventana.Height) = (1280, 900);
            Vaciar();
            return Assert.IsType<T>(fondo.Children.Cast<UIElement>().Single(x => x is not Header));
        }

        private static T Control<T>(FrameworkElement dueño, string nombre) where T : class => Assert.IsAssignableFrom<T>(dueño.FindName(nombre));

        private static bool HayVelo(MainWindow ventana) => ((Grid)ventana.Content).Children.OfType<Rectangle>().Any();

        [Fact]
        public void Se_atenua_la_ventana_y_el_detalle_se_despliega() => Probar(ventana =>
        {
            Assert.False(HayVelo(ventana));
            var respuesta = MessageBoxResult.None;
            Contestar(() => respuesta = Mensaje.Mostrar("No se ha podido guardar la gestión", "El archivo de resultados está abierto.", detalle: "Detalle técnico",
                    si: "Volver a intentarlo", no: "Cancelar"), "SiBtn_Click", "70_mensaje", mensaje =>
            {
                Assert.True(HayVelo(ventana));
                Assert.Same(ventana, mensaje.Owner);
                Assert.False(Control<Border>(mensaje, "DetalleBorder").IsVisible);
                Capturar(ventana, "71_con_velo");
                Invocar(mensaje, "VerDetalleBtn_Click", null, null);
                Vaciar();
                Assert.True(Control<Border>(mensaje, "DetalleBorder").IsVisible);
                Assert.Equal("Ocultar detalle", Control<Button>(mensaje, "VerDetalleBtn").Content);
            });
            Assert.Equal(MessageBoxResult.Yes, respuesta);
            Assert.False(HayVelo(ventana));

            // Escape y Alt+F4 responden lo que no cambia nada.
            Contestar(() => respuesta = Mensaje.Mostrar("¿Seguro?", error: false, si: "Sí", no: "No"), "NoBtn_Click", antes: m =>
            {
                Assert.True(Control<Button>(m, "NoBtn").IsCancel);
                Assert.False(Control<Grid>(m, "IconoPanel").IsVisible);
                Assert.False(Control<TextBlock>(m, "TextoText").IsVisible);
            });
            Assert.Equal(MessageBoxResult.No, respuesta);
        });

        [Fact]
        public void Sin_la_ventana_principal_sale_encima_de_todo() => Probar(ventana =>
        {
            ventana.Hide();
            Contestar(() => Mensaje.Error("El programa no se puede abrir", new Exception("x"), boton: "Cerrar"), "SiBtn_Click", "72_sin_ventana", m =>
            {
                Assert.Null(m.Owner);
                Assert.True(m.Topmost);
                Assert.True(m.ShowInTaskbar);
            });
        });

        /// <summary>Al terminar una gestión con el archivo ocupado: reintentar, y si no, guardarla aparte.</summary>
        [Fact]
        public void Guardar_una_gestion_con_el_archivo_ocupado() => Probar(ventana =>
        {
            var gestion = Gestion.Leer(Resultados, out _)[0];
            int antes = File.ReadAllLines(Resultados).Length;
            var ocupado = File.Open(Resultados, FileMode.Open, FileAccess.Read, FileShare.Read);
            Contestar(() => MainView.GuardarGestion(gestion), "SiBtn_Click", "73_guardar", m =>
            {
                Assert.StartsWith("El archivo está abierto en otro programa", Control<TextBlock>(m, "TextoText").Text);
                Assert.Equal("Guardarla aparte", Control<Button>(m, "NoBtn").Content);
                ocupado.Dispose();
            });
            Assert.Equal(antes + 1, File.ReadAllLines(Resultados).Length);
        });

        [Fact]
        public void Configuracion_explica_todos_los_errores_a_la_vez_y_no_borra_nada() => Probar(ventana =>
        {
            var vista = Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem");
            string antes = File.ReadAllText(Archivos.RutaConfiguracion);
            string clientes = Path.Combine(Carpeta, "clientes.txt");
            File.WriteAllText(clientes, "A\tUno\tB1\r\nmal\r\n");
            TextBox Campo(string nombre) => Control<TextBox>(vista, nombre + "TB");
            TextBlock Error(string nombre) => Control<TextBlock>(vista, nombre + "Error");
            var aviso = Control<TextBlock>(vista, "avisoText");

            Campo("empresas").Text = clientes;
            Campo("tipos").Text = "";
            Campo("gestionesRecientes").Text = "23";
            Campo("inactividad").Text = "abc";
            Invocar(vista, "SaveConfiguration");
            Vaciar();
            Assert.Equal("La línea 2 del archivo de empresas no tiene 3 campos separados por tabuladores.", Error("empresas").Text);
            Assert.Equal("Falta la ruta del archivo.", Error("tipos").Text);
            Assert.Equal("Escriba un número entre 0 y 10.", Error("gestionesRecientes").Text);
            Assert.Equal("Escriba un número entre 0 y 1440.", Error("inactividad").Text);
            Assert.False(Error("resultados").IsVisible);
            Assert.True(aviso.IsVisible);
            Assert.Equal(2, Campo("empresas").BorderThickness.Left);
            Assert.Equal((clientes, "23", "abc"), (Campo("empresas").Text, Campo("gestionesRecientes").Text, Campo("inactividad").Text));
            Assert.Equal(antes, File.ReadAllText(Archivos.RutaConfiguracion));
            Capturar(ventana, "74_configuracion_errores");

            // Al corregir un campo desaparece su error.
            Campo("gestionesRecientes").Text = "3";
            Assert.False(Error("gestionesRecientes").IsVisible);
            Assert.Equal(1, Campo("gestionesRecientes").BorderThickness.Left);
            Assert.True(aviso.IsVisible);
            Invocar(vista, "restablecerBtn_Click", null, null);
            Assert.False(Error("empresas").IsVisible || Error("tipos").IsVisible || Error("inactividad").IsVisible || aviso.IsVisible);
        });

        [Fact]
        public void Configuracion_pregunta_antes_de_crear_un_archivo() => Probar(ventana =>
        {
            var vista = Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem");
            string nuevo = Path.Combine(Carpeta, "nuevos.txt");
            Control<TextBox>(vista, "tiposTB").Text = nuevo;
            Contestar(() => Invocar(vista, "SaveConfiguration"), "NoBtn_Click", "75_crear_archivo");
            Assert.False(File.Exists(nuevo));
            Assert.Equal("Este archivo no existe.", Control<TextBlock>(vista, "tiposError").Text);

            Contestar(() => Invocar(vista, "SaveConfiguration"), "SiBtn_Click");
            Assert.True(File.Exists(nuevo));
            Assert.Equal(nuevo, Global.GlobalConfiguration.ruta_archivo_tipos);
            Assert.False(Control<TextBlock>(vista, "avisoText").IsVisible);
        });

        [Fact]
        public void Gestiones_avisa_de_las_lineas_ilegibles_en_una_franja() => Probar(ventana =>
        {
            var vista = Ir<Views.Gestiones.Gestiones>(ventana, "GestionesMenuItem");
            var franja = Control<Border>(vista, "IlegiblesPanel");
            Esperar(() => franja.IsVisible);
            Assert.StartsWith("Hay 7 líneas del archivo", Control<TextBlock>(vista, "IlegiblesText").Text);
            var lista = Control<ItemsControl>(vista, "IlegiblesLista");
            Assert.False(lista.IsVisible);
            Capturar(ventana, "76_franja");
            Invocar(vista, "VerIlegiblesBtn_Click", null, null);
            Vaciar();
            Assert.Equal(new[] { "ilegible 0 con cosas", "… y 2 más" }, new[] { lista.Items[0], lista.Items[5] });
            Capturar(ventana, "77_franja_abierta");
            Assert.True(Control<FrameworkElement>(vista, "Paginador").TranslatePoint(new Point(0, 40), ventana).Y < 900);

            Invocar(vista, "CerrarIlegiblesBtn_Click", null, null);
            Assert.False(franja.IsVisible);
        }, () => File.AppendAllLines(Resultados, Enumerable.Range(0, 7).Select(i => $"ilegible {i}\tcon cosas")));

        [Fact]
        public void Si_no_se_pueden_leer_las_gestiones_se_puede_reintentar() => Probar(ventana =>
        {
            var ocupado = File.Open(Resultados, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Views.Gestiones.Gestiones? vista = null;
            MensajeEsperado = "No se han podido leer las gestiones | El archivo está abierto en otro programa";
            vista = Ir<Views.Gestiones.Gestiones>(ventana, "GestionesMenuItem");
            Esperar(() => MensajeEsperado == null);
            ocupado.Dispose();
            Vaciar();
            Invocar(vista, "GridGestionesLoaded", null, null);
            Esperar(() => Control<StackPanel>(vista, "GestionesStackPanel").Children.Count == 11);
        });
    }
}
