using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Configuracion;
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

        [Fact]
        public void En_tres_filas_los_datos_van_debajo_y_se_cambia_en_Configuracion() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            var inicio = new Inicio();
            inicio.Elegir("Construcciones Peñalver", "IVA trimestral");
            inicio.Comentario.Text = "Falta la factura de noviembre";
            Rect Zona(string nombre)
            {
                var control = inicio.Control<FrameworkElement>(nombre);
                return control.TransformToAncestor(inicio.Vista).TransformBounds(new Rect(control.RenderSize));
            }
            void Elegir(int filas)
            {
                Invocar(inicio.Ventana, "ConfiguracionMenuItem_Click", null, null);
                Vaciar();
                var configuracion = Campo<ConfiguracionUserControl>(inicio.Ventana, "configuracionUserControl");
                var opciones = Campo<RadioButton[]>(configuracion, "_filas");
                var guardar = (Button)configuracion.FindName("guardarBtn");
                Assert.True(opciones[filas == 3 ? 0 : 1].IsChecked);
                Assert.False(guardar.IsEnabled);
                opciones[filas - 2].IsChecked = true;
                Assert.True(guardar.IsEnabled);
                Invocar(configuracion, "SaveConfiguration");
                Assert.False(guardar.IsEnabled);
                Assert.Contains($"\"inicio_en_tres_filas\":{(filas == 3 ? "true" : "false")}", File.ReadAllText(Archivos.RutaConfiguracion));
                Invocar(inicio.Ventana, "Inicio_Click", null, null);
                Vaciar();
            }

            Rect datosAlLado = Zona("DatosBorder"), botonAlLado = Zona("IniciarBtn");
            Assert.True(datosAlLado.Left > Zona("TiposListBox").Right);

            Elegir(3);
            Rect datos = Zona("DatosBorder"), boton = Zona("IniciarBtn");
            Assert.True(datos.Top > Zona("EmpresasListBox").Bottom && datos.Top > Zona("TiposListBox").Bottom);
            Assert.True(datos.Bottom < Zona("RecientesBorder").Top);
            Assert.Equal(Zona("ColumnasPanel").Width, datos.Width, 1.0);
            Assert.True(boton.Left > Zona("CobrarCB").Right && Zona("CobrarCB").Left > Zona("comentarioTB").Right);
            double Centro(string nombre) => Zona(nombre).Top + Zona(nombre).Height / 2;
            Assert.Equal(Centro("comentarioTB"), Centro("CobrarCB"), 1.0);
            Assert.Equal(Centro("DatosBorder"), Centro("IniciarBtn"), 1.0);
            Assert.Equal(Zona("empresaTB").Right, Zona("comentarioTB").Right, 1.0);
            Assert.Equal(Zona("tipoTB").Left, Zona("CobrarCB").Left, 1.0);
            // Lo que se estaba escribiendo no se pierde.
            Assert.Equal((("Construcciones Peñalver", "IVA trimestral"), "Falta la factura de noviembre"), (inicio.Elegidos, inicio.Comentario.Text));
            Assert.True(inicio.Iniciar.IsEnabled);
            Capturar(inicio.Ventana, "inicio_tres_filas");
            ComprobarAlto(inicio);

            foreach (int ancho in new[] { 1000, 700 })
            {
                inicio.Ventana.Width = ancho;
                Vaciar();
                Assert.True(Zona("IniciarBtn").Right <= Zona("DatosBorder").Right);
                Assert.Equal(Zona("empresaTB").Right, Zona("comentarioTB").Right, 1.0);
                Capturar(inicio.Ventana, $"inicio_tres_filas_{ancho}");
            }
            inicio.Ventana.Width = 1280;

            Elegir(2);
            Assert.Equal((datosAlLado, botonAlLado), (Zona("DatosBorder"), Zona("IniciarBtn")));
            Capturar(inicio.Ventana, "inicio_dos_filas_otra_vez");
            inicio.Ventana.Close();

            // Guardado en tres filas, se abre ya así.
            Configurar(c => c.inicio_en_tres_filas = true);
            inicio = new Inicio();
            Assert.True(Zona("DatosBorder").Top > Zona("EmpresasListBox").Bottom);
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
        public void Los_nombres_que_no_caben_van_en_una_linea_con_barra_horizontal() => EnHiloDeInterfaz(() =>
        {
            Preparar();
            string empresas = Path.Combine(Carpeta, "empresas.txt");
            File.WriteAllLines(empresas, File.ReadAllLines(empresas).Select(l =>
                l.Replace("Bar Los Olivos", "Comunidad de Propietarios de la Avenida de la Constitución, números 14, 16 y 18, y garajes de la calle Mayor")));
            Configurar(c => c.inicio_en_tres_filas = true);
            var inicio = new Inicio();
            Vaciar();
            var barra = Hijo<ScrollViewer>(inicio.Empresas)!;
            Assert.True(barra.ScrollableWidth > 0);
            Assert.Equal(0, Hijo<ScrollViewer>(inicio.Tipos)!.ScrollableWidth);
            Assert.All(Enumerable.Range(0, 5), i => Assert.Equal(40, ((ListBoxItem)inicio.Empresas.ItemContainerGenerator.ContainerFromIndex(i)).ActualHeight));
            Capturar(inicio.Ventana, "inicio_barra");

            inicio.Cobrar.IsChecked = true;
            inicio.Empresas.Elegido = inicio.Empresas.PorNombre("Agrícola Montenegro");
            Vaciar();
            Assert.Equal(0, barra.HorizontalOffset);
            barra.ScrollToRightEnd();
            Capturar(inicio.Ventana, "inicio_barra_final");
            inicio.Empresa.Text = "co";
            Vaciar();
            Assert.Equal(0, barra.HorizontalOffset);
            Capturar(inicio.Ventana, "inicio_barra_intro");
            inicio.Ventana.Close();
        });

        private static T? Hijo<T>(DependencyObject padre) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(padre); i++)
            {
                var hijo = System.Windows.Media.VisualTreeHelper.GetChild(padre, i);
                if ((hijo as T ?? Hijo<T>(hijo)) is T encontrado)
                    return encontrado;
            }
            return null;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void La_ventana_se_abre_como_se_dejo_y_las_listas_la_llenan(bool tresFilas) => EnHiloDeInterfaz(() =>
        {
            Preparar();
            Configurar(c => c.inicio_en_tres_filas = tresFilas);
            MainWindow Abrir()
            {
                var nueva = new MainWindow { ShowInTaskbar = false, ShowActivated = false };
                nueva.Show();
                Esperar(() => nueva.IsLoaded);
                Vaciar();
                return nueva;
            }
            Rect Sitio(Window v) => new(v.Left, v.Top, v.ActualWidth, v.ActualHeight);

            var ventana = Abrir();
            // Media pantalla de ancho y más alta de lo que pide Inicio.
            var elegido = new Rect(20, 0, 960, SystemParameters.WorkArea.Height - 10);
            (ventana.Left, ventana.Top, ventana.Width, ventana.Height) = (elegido.X, elegido.Y, elegido.Width, elegido.Height);
            Vaciar();
            ventana.Close();

            ventana = Abrir();
            Assert.Equal(elegido, Sitio(ventana));
            Capturar(ventana, "inicio_media_pantalla_" + (tresFilas ? 3 : 2));
            var vista = Campo<MainView>(ventana, "mainView");
            var pagina = (ScrollViewer)vista.FindName("PageScrollViewer");
            var lista = (ListaCatalogo)vista.FindName("EmpresasListBox");
            void SinHueco()
            {
                Vaciar();
                Assert.Equal(0, pagina.ScrollableHeight);
                Assert.InRange(pagina.ViewportHeight - ((FrameworkElement)vista.FindName("ContenidoPanel")).DesiredSize.Height, 0, 1);
            }
            SinHueco();
            Assert.True(lista.ActualHeight > 320);
            // El recuadro azul no se alarga con las listas.
            Assert.InRange(((Border)vista.FindName("DatosBorder")).ActualHeight, 100, 406);

            // Al volver a Inicio no cambia; si se deja más baja del mínimo, crece hasta él.
            Invocar(ventana, "ConfiguracionMenuItem_Click", null, null);
            Vaciar();
            Invocar(ventana, "Inicio_Click", null, null);
            SinHueco();
            Assert.Equal(elegido, Sitio(ventana));
            Invocar(ventana, "ConfiguracionMenuItem_Click", null, null);
            ventana.Height = 500;
            Vaciar();
            Invocar(ventana, "Inicio_Click", null, null);
            SinHueco();
            Assert.Equal(320, lista.ActualHeight, 1.0);
            ventana.Height = elegido.Height;
            SinHueco();
            Assert.Equal(elegido, Sitio(ventana));
            ventana.WindowState = WindowState.Maximized;
            Vaciar();
            ventana.Close();

            // Maximizada, y al restaurarla vuelve a su sitio.
            ventana = Abrir();
            Assert.Equal(WindowState.Maximized, ventana.WindowState);
            Assert.Equal(elegido, ventana.RestoreBounds);
            ventana.WindowState = WindowState.Normal;
            Vaciar();
            Assert.Equal(elegido, Sitio(ventana));

            // En una pantalla que ya no está: se conserva el tamaño, pero se abre donde se vea.
            ventana.Left = -20000;
            Vaciar();
            ventana.Close();
            ventana = Abrir();
            Assert.True(ventana.Left > -10000);
            Assert.Equal(elegido.Size, Sitio(ventana).Size);
            Assert.Equal("prueba", Global.GlobalConfiguration.usuario);
            ventana.Close();
        });

        [Theory]
        [InlineData(false, 960, 500)]
        [InlineData(true, 960, 500)]
        [InlineData(false, 500, 400)]
        [InlineData(true, 400, 300)]
        public void Si_se_cerro_demasiado_pequeña_se_abre_ya_con_el_minimo(bool tresFilas, double ancho, double alto) => EnHiloDeInterfaz(() =>
        {
            Preparar();
            Configurar(c =>
            {
                c.inicio_en_tres_filas = tresFilas;
                c.ventana_principal = new Configuration.Configuration.Ventana(60, 40, ancho, alto, false);
            });

            var ventana = new MainWindow { ShowInTaskbar = false, ShowActivated = false };
            bool cambiaALaVista = false;
            ventana.SizeChanged += (_, _) => cambiaALaVista |= IsWindowVisible(new System.Windows.Interop.WindowInteropHelper(ventana).Handle);
            ventana.Show();
            Esperar(() => ventana.IsLoaded);
            Vaciar();

            var vista = Campo<MainView>(ventana, "mainView");
            var columnas = (PanelFlexible)vista.FindName("ColumnasPanel");
            Assert.Equal(0, ((ScrollViewer)vista.FindName("PageScrollViewer")).ScrollableHeight);
            Assert.Equal(320, ((ListaCatalogo)vista.FindName("EmpresasListBox")).ActualHeight, 1.0);
            Assert.All(columnas.Children.Cast<UIElement>(), c => Assert.Equal(0, c.TranslatePoint(default, columnas).Y));
            Assert.False(cambiaALaVista);
            Assert.Equal((60, 40), (ventana.Left, ventana.Top));
            ventana.Close();
        });

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr ventana);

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
