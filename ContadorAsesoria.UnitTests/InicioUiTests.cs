using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>La vista Inicio: elegir, iniciar y repetir una gestión reciente.</summary>
    [Collection("Gestión en curso")]
    public sealed class InicioUiTests : PruebaDeInterfaz
    {
        private readonly ITestOutputHelper _salida;

        public InicioUiTests(ITestOutputHelper salida) : base(salida) => _salida = salida;

        /// <summary>La aplicación abierta en Inicio, con sus controles a mano.</summary>
        private sealed class Inicio
        {
            public MainWindow Ventana { get; }
            public MainView Vista { get; }

            public Inicio(double ancho = 1280, double alto = 900)
            {
                Ventana = AbrirVentana(ancho, alto);
                Vaciar();
                Vista = Campo<MainView>(Ventana, "mainView");
            }

            public T Control<T>(string nombre) where T : class => Assert.IsAssignableFrom<T>(Vista.FindName(nombre));

            public TextBox Empresa => Control<TextBox>("empresaTB");
            public TextBox Tipo => Control<TextBox>("tipoTB");
            public TextBox Comentario => Control<TextBox>("comentarioTB");
            public CheckBox Cobrar => Control<CheckBox>("CobrarCB");
            public Button Iniciar => Control<Button>("IniciarBtn");
            public ListaCatalogo Empresas => Control<ListaCatalogo>("EmpresasListBox");
            public ListaCatalogo Tipos => Control<ListaCatalogo>("TiposListBox");
            public ScrollViewer Pagina => Control<ScrollViewer>("PageScrollViewer");
            public Button[] Recientes => Control<Panel>("GestionesRecientesStackPanel").Children.OfType<Button>().ToArray();

            public Button Reciente(string empresa) =>
                Recientes.First(b => AutomationProperties.GetName(b).StartsWith("Rellenar con los datos de " + empresa + ","));

            public (string?, string?) Elegidos => (Empresas.Elegido?.Nombre, Tipos.Elegido?.Nombre);

            public void Elegir(string empresa, string tipo)
            {
                Empresas.Elegido = Empresas.PorNombre(empresa);
                Tipos.Elegido = Tipos.PorNombre(tipo);
            }
        }

        private static void Intro(UIElement control, RoutedEvent? evento = null) =>
            control.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(control)!, 0, Key.Enter)
            {
                RoutedEvent = evento ?? Keyboard.KeyDownEvent
            });

        private static void Pulsar(Button boton) => boton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        private static void DobleClic(Button fila) =>
            fila.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = System.Windows.Controls.Control.MouseDoubleClickEvent });

        private static GestionEnCurso[] EnCurso() => Application.Current.Windows.OfType<GestionEnCurso>().ToArray();

        /// <summary>Finaliza la única gestión en curso y devuelve la línea que se ha guardado.</summary>
        private Gestion Finalizar(Inicio inicio)
        {
            var ventana = Assert.Single(EnCurso());
            Esperar(() => ventana.IsLoaded);
            Assert.False(inicio.Ventana.IsVisible);
            Invocar(ventana, "StopButton_Click", null, null);
            Vaciar();
            Assert.True(inicio.Ventana.IsVisible);
            Assert.True(Gestion.TryParse(File.ReadAllLines(Resultados).Last(), out var guardada));
            return guardada;
        }

        private void Preparar()
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar();
        }

        [Fact]
        public void Intro_elige_la_primera_y_pasa_al_campo_siguiente() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            var inicio = new Inicio();
            IInputElement? Foco() => FocusManager.GetFocusedElement(inicio.Ventana);

            inicio.Empresa.Focus();
            inicio.Empresa.Text = "zzz";
            Intro(inicio.Empresa);
            Assert.Null(inicio.Empresas.Elegido);
            Assert.Same(inicio.Empresa, Foco());

            inicio.Empresa.Text = "co";
            Intro(inicio.Empresa);
            Assert.Equal("Comunidad Calle Mayor 14", inicio.Empresas.Elegido?.Nombre);
            Assert.Same(inicio.Tipo, Foco());
            Assert.False(inicio.Iniciar.IsEnabled);

            inicio.Tipo.Text = "zzz";
            Intro(inicio.Tipo);
            Assert.Null(inicio.Tipos.Elegido);
            Assert.Same(inicio.Tipo, Foco());

            inicio.Tipo.Text = "con";
            Intro(inicio.Tipo);
            Assert.Equal("Contabilidad", inicio.Tipos.Elegido?.Nombre);
            Assert.Same(inicio.Iniciar, Foco());
            Assert.True(inicio.Iniciar.IsEnabled);
            Assert.Empty(EnCurso());
            inicio.Ventana.Close();
        });

        [Fact]
        public void Iniciar_solo_con_empresa_y_tipo_y_guarda_lo_elegido() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            var inicio = new Inicio();
            string[] antes = File.ReadAllLines(Resultados);
            TextBlock Texto(string nombre) => inicio.Control<TextBlock>(nombre);

            Assert.False(inicio.Iniciar.IsEnabled);
            Assert.False(inicio.Cobrar.IsChecked);
            Assert.Equal(("Elija una empresa", "Elija un tipo"), (Texto("EmpresaElegidaText").Text, Texto("TipoElegidoText").Text));

            // Con una sola coincidencia queda elegida.
            inicio.Empresa.Text = "penalver";
            Assert.Equal("Construcciones Peñalver", Texto("EmpresaElegidaText").Text);
            Assert.False(inicio.Iniciar.IsEnabled);
            inicio.Empresa.Text = "";
            inicio.Tipo.Text = "iva";
            Assert.Equal(("Elija una empresa", "IVA trimestral"), (Texto("EmpresaElegidaText").Text, Texto("TipoElegidoText").Text));
            Assert.False(inicio.Iniciar.IsEnabled);

            inicio.Elegir("Bar Los Olivos", "Renta");
            Assert.True(inicio.Iniciar.IsEnabled);
            inicio.Comentario.Text = "Borrador";
            inicio.Cobrar.IsChecked = true;
            Pulsar(inicio.Iniciar);
            var guardada = Finalizar(inicio);

            Assert.Equal(antes, File.ReadAllLines(Resultados).SkipLast(1));
            Assert.Equal(("prueba", "Bar Los Olivos", "B00000003", "Renta", "Borrador", true),
                (guardada.Usuario, guardada.Empresa.Nombre, guardada.Empresa.NIF, guardada.Tipo.Nombre, guardada.Comentario, guardada.Cobrar));
            Assert.Equal(DateTime.Now, guardada.FechaInicio, TimeSpan.FromSeconds(10));
            // Al volver, la gestión recién guardada encabeza las recientes.
            Assert.StartsWith("Rellenar con los datos de Bar Los Olivos, Renta", AutomationProperties.GetName(inicio.Recientes[0]));
            inicio.Ventana.Close();
        });

        [Fact]
        public void Una_reciente_rellena_los_datos_con_doble_clic_o_con_Intro_y_no_se_inicia() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            var inicio = new Inicio();
            Assert.Equal(5, inicio.Recientes.Length);
            inicio.Empresa.Text = "co";
            inicio.Tipo.Text = "zzz";

            // Un clic no inicia nada ni rellena nada.
            var fila = inicio.Reciente("Bar Los Olivos");
            Pulsar(fila);
            Assert.Empty(EnCurso());
            Assert.Equal((null, null), inicio.Elegidos);

            DobleClic(fila);
            Vaciar();
            Assert.Empty(EnCurso());
            Assert.True(inicio.Ventana.IsVisible);
            Assert.Equal(("Horario de festivos", false), (inicio.Comentario.Text, inicio.Cobrar.IsChecked));
            Assert.True(inicio.Iniciar.IsEnabled);
            Assert.Equal(("", ""), (inicio.Empresa.Text, inicio.Tipo.Text));
            Assert.Equal(("Bar Los Olivos", "Consulta"), inicio.Elegidos);
            Assert.Same(inicio.Empresas.Elegido, inicio.Empresas.SelectedItem);
            Assert.Same(inicio.Tipos.Elegido, inicio.Tipos.SelectedItem);
            Capturar(inicio.Ventana, "inicio_rellenada");

            // Solo se inicia al pulsar el botón.
            Pulsar(inicio.Iniciar);
            var guardada = Finalizar(inicio);
            Assert.Equal(("Bar Los Olivos", "Consulta", "Horario de festivos", false),
                (guardada.Empresa.Nombre, guardada.Tipo.Nombre, guardada.Comentario, guardada.Cobrar));

            Intro(inicio.Reciente("Panadería La Espiga"), Keyboard.PreviewKeyDownEvent);
            Vaciar();
            Assert.Empty(EnCurso());
            Assert.Equal(("Panadería La Espiga", "Altas y bajas"), inicio.Elegidos);
            Pulsar(inicio.Iniciar);
            guardada = Finalizar(inicio);
            Assert.Equal(("Panadería La Espiga", "Altas y bajas", "Baja por maternidad", true),
                (guardada.Empresa.Nombre, guardada.Tipo.Nombre, guardada.Comentario, guardada.Cobrar));
            inicio.Ventana.Close();
        });

        [Fact]
        public void Una_reciente_de_una_empresa_que_ya_no_existe_rellena_lo_demas() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            string empresas = Path.Combine(Carpeta, "empresas.txt");
            File.WriteAllLines(empresas, File.ReadAllLines(empresas).Where(l => !l.StartsWith("OLI\t")));
            var inicio = new Inicio();
            inicio.Elegir("Academia Delta", "Renta");

            Gestion gestion = Gestion.LeerRecientes(Resultados, 5).Single(g => g.Empresa.Nombre == "Bar Los Olivos");
            Invocar(inicio.Vista, "RellenarCon", gestion);

            Assert.Empty(EnCurso());
            Assert.True(inicio.Ventana.IsVisible);
            Assert.Equal((null, "Consulta"), inicio.Elegidos);
            Assert.Equal(("Horario de festivos", false), (inicio.Comentario.Text, inicio.Cobrar.IsChecked));
            Assert.False(inicio.Iniciar.IsEnabled);
            inicio.Ventana.Close();
        });

        [Fact]
        public void Capturas_con_los_datos_del_diseño() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            var inicio = new Inicio();
            Capturar(inicio.Ventana, "inicio_sin_elegir");

            inicio.Empresa.Text = "co";
            inicio.Elegir("Construcciones Peñalver", "IVA trimestral");
            inicio.Cobrar.IsChecked = true;
            Capturar(inicio.Ventana, "inicio");
            ComprobarAlto(inicio);

            // Algo estrecha: las columnas se encogen y siguen en una fila.
            double altoAncha = inicio.Pagina.ExtentHeight;
            inicio.Ventana.Width = 880;
            Vaciar();
            Assert.Equal(altoAncha, inicio.Pagina.ExtentHeight, 1.0);
            Capturar(inicio.Ventana, "inicio_encogida");

            // Más estrecha: bajan de línea. Al volver a Inicio, la ventana se ensancha para verlas en una fila.
            inicio.Ventana.Width = 700;
            Vaciar();
            Assert.True(inicio.Pagina.ExtentHeight > altoAncha + 300);
            Capturar(inicio.Ventana, "inicio_estrecha");
            inicio.Pagina.ScrollToEnd();
            Capturar(inicio.Ventana, "inicio_estrecha_abajo");
            ComprobarAlto(inicio);
            Assert.Equal(altoAncha, inicio.Pagina.ExtentHeight, 1.0);
            inicio.Ventana.Close();
        });

        /// <summary>
        /// Al volver a Inicio, el alto se ajusta a lo que muestra; si no cabe en la pantalla, sale la barra.
        /// </summary>
        private void ComprobarAlto(Inicio inicio)
        {
            inicio.Ventana.Visibility = Visibility.Hidden;
            inicio.Ventana.Visibility = Visibility.Visible;
            Vaciar();
            double maximo = SystemParameters.WorkArea.Height - 40;
            _salida.WriteLine($"ventana {inicio.Ventana.ActualHeight} de {maximo}, contenido {inicio.Pagina.ExtentHeight}");
            Assert.True(inicio.Ventana.ActualHeight <= maximo + 1);
            if (inicio.Ventana.ActualHeight < maximo - 1)
                Assert.Equal(inicio.Pagina.ExtentHeight, inicio.Pagina.ViewportHeight, 1.0);
        }

        [Fact]
        public void Nombres_muy_largos() => EnHiloDeInterfaz(() =>
        {
            string empresa = "Sociedad Cooperativa Andaluza de Transportes, Logística y Almacenamiento Frigorífico de la Comarca " + new string('X', 60);
            string tipo = "Declaración resumen anual de operaciones con terceras personas y regularización extraordinaria de ejercicios anteriores";
            File.WriteAllLines(Path.Combine(Carpeta, "empresas.txt"), new[] { $"LARGUÍSIMA\t{empresa}\tB00000001" });
            File.WriteAllLines(Path.Combine(Carpeta, "tipos.txt"), new[] { $"RESUMENANUAL\t{tipo}" });
            var gestion = new Gestion
            {
                Usuario = "prueba", Empresa = new Empresa { Nombre = empresa, NIF = "B00000001" }, Tipo = new Tipo { Nombre = tipo },
                Cobrar = false, FechaInicio = DateTime.Today.AddDays(-40).AddHours(12), FechaFin = DateTime.Today.AddDays(-40).AddHours(150),
                TiempoTotal = "138:00:00"
            };
            File.WriteAllLines(Resultados, new[] { Gestion.Cabecera, gestion.ALinea() });
            Configurar();

            var inicio = new Inicio();
            inicio.Elegir(empresa, tipo);
            Vaciar();
            var panel = (Border)((Grid)inicio.Iniciar.Parent).Parent;
            Assert.Equal(330, panel.ActualWidth, 1.0);
            Assert.Equal(87, inicio.Control<TextBlock>("EmpresaElegidaText").ActualHeight, 1.0);
            Capturar(inicio.Ventana, "inicio_nombres_largos");
            inicio.Ventana.Width = 700;
            Vaciar();
            Assert.Equal(0, inicio.Pagina.ScrollableWidth);
            Capturar(inicio.Ventana, "inicio_nombres_largos_estrecha");
            inicio.Ventana.Close();
        });

        [Fact]
        public void Sin_datos() => EnHiloDeInterfaz(() =>
        {
            File.WriteAllText(Path.Combine(Carpeta, "empresas.txt"), "");
            File.WriteAllText(Path.Combine(Carpeta, "tipos.txt"), "");
            Configurar();

            var inicio = new Inicio();
            Assert.Empty(inicio.Recientes);
            Assert.False(inicio.Control<Border>("RecientesBorder").IsVisible);
            Assert.False(inicio.Iniciar.IsEnabled);
            Intro(inicio.Empresa);
            Intro(inicio.Tipo);
            Assert.Equal((null, null), inicio.Elegidos);
            ComprobarAlto(inicio);
            Capturar(inicio.Ventana, "inicio_sin_datos");
            inicio.Ventana.Close();
        });

        [Fact]
        public void Con_400_empresas() => EnHiloDeInterfaz(() =>
        {
            File.WriteAllLines(Path.Combine(Carpeta, "empresas.txt"),
                Enumerable.Range(1, 400).Select(i => $"E{i:000}\tEmpresa Ejemplo {i:000} SL\tB{i:00000000}"));
            File.WriteAllLines(Path.Combine(Carpeta, "tipos.txt"), Enumerable.Range(1, 25).Select(i => $"T{i:00}\tTipo {i:00}"));
            Configurar();

            var inicio = Medir("abrir con 400 empresas", 3000, () => new Inicio());
            Assert.Equal(400, inicio.Empresas.Items.Count);
            Medir("buscar", 500, () => { inicio.Empresa.Text = "ejemplo 3"; Vaciar(); return 0; });
            Assert.Equal(100, inicio.Empresas.Items.Count);
            inicio.Empresa.Text = "";
            inicio.Empresas.Elegido = inicio.Empresas.PorNombre("Empresa Ejemplo 250 SL");
            Vaciar();
            Capturar(inicio.Ventana, "inicio_400_empresas");
            inicio.Ventana.Close();
        });
    }
}
