using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Views.Datos;
using ContadorAsesoria.Views.Gestiones;
using ContadorAsesoria.Views.Seguimiento;
using ContadorAsesoria.Windows;
using ContadorAsesoria.Windows.Utils;
using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ConfigurationManager = System.Configuration.ConfigurationManager;


namespace ContadorAsesoria
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    /// 


    public partial class MainWindow : Window
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private MainView? mainView;
        private Gestiones? gestionUserControl;
        private ConfiguracionUserControl? configuracionUserControl;
        private DatosView? datosView;
        private SeguimientoView? seguimientoView;
        private UIElement? _vistaActual;

        /// <summary>La configuración o los datos no son válidos y no se debe abrir la ventana.</summary>
        public bool ArranqueCancelado { get; private set; }


        public delegate void GestionesHandler(object sender, RoutedEventArgs e);
        public static GestionesHandler? GestionesEvent;

        public delegate void InicioHandler(object sender, RoutedEventArgs e);
        public static InicioHandler? InicioEvent;

        public delegate void ConfiguracionHandler(object sender, RoutedEventArgs e);
        public static ConfiguracionHandler? ConfiguracionEvent;

        public delegate void DatosHandler(object sender, RoutedEventArgs e);
        public static DatosHandler? DatosEvent;

        public delegate void SeguimientoHandler(object sender, RoutedEventArgs e);
        public static SeguimientoHandler? SeguimientoEvent;


        public MainWindow()
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                Global.mainWindow = this;

                LoadConfigurationOrCreateDefault();
                if (ArranqueCancelado)
                    return;

                ComprobarYCargarArchivos();
                if (ArranqueCancelado)
                    return;

                // Asignación, no "+=": son estáticos y solo atiende la última ventana.
                GestionesEvent = GestionesMenuItem_Click;
                InicioEvent = Inicio_Click;
                ConfiguracionEvent = ConfiguracionMenuItem_Click;
                DatosEvent = DatosMenuItem_Click;
                SeguimientoEvent = SeguimientoMenuItem_Click;
                Zoom.Cambiado = Zoom_Cambiado;

                InitializeComponent();

                mainView = new MainView();
                MostrarVista(mainView);
            }
            catch (Exception ex)
            {
                Logger.Error("MainWindow contructor: " + ex.Message + "\n" + ex.StackTrace);
                ArranqueCancelado = true;
                Mensaje.Error("El programa no se puede abrir", ex, boton: "Cerrar");
            }
            
        }

        // ------------------------------------------------------------
        //  Sitio y tamaño de la ventana
        // ------------------------------------------------------------

        /// <summary>
        /// Se le está poniendo el tamaño de la última vez. Al cambiar el ancho ya se coloca Inicio, que todavía no
        /// tiene que ajustarla: el alto que calculase lo borraría el guardado.
        /// </summary>
        public bool RecuperandoVentana { get; private set; }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            Application.Current.SessionEnding += Aplicacion_SessionEnding;
            try
            {
                RecuperarVentana();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "RecuperarVentana");
            }
            finally
            {
                RecuperandoVentana = false;
            }
        }

        private void RecuperarVentana()
        {
            if (Global.GlobalConfiguration.ventana_principal is not { ancho: > 0, alto: > 0 } anterior)
                return;

            RecuperandoVentana = true;

            // Si ya no está la pantalla en la que se dejó, se abre donde diga Windows. Tiene que verse el título para moverla.
            var titulo = new Rect(anterior.izquierda, anterior.arriba, anterior.ancho, 30);
            var pantallas = System.Windows.Forms.Screen.AllScreens.Select(p => Pantalla.ZonaDeTrabajo(this, p)).ToList();
            int indice = pantallas.FindIndex(p => Rect.Intersect(p, titulo) is { IsEmpty: false, Width: >= 100, Height: >= 15 });
            if (indice >= 0)
                (Left, Top) = (anterior.izquierda, anterior.arriba);

            // Los bordes invisibles de Windows pueden sobresalir un poco de la pantalla.
            Rect zona = indice >= 0 ? pantallas[indice] : Pantalla.ZonaDeTrabajo(this);
            Width = Math.Min(anterior.ancho, zona.Width + 16);
            Height = Math.Min(anterior.alto, zona.Height + 16);

            // Si se dejó más pequeña de lo que necesita Inicio, crece ya, antes de verse.
            UpdateLayout();
            RecuperandoVentana = false;
            mainView?.AjustarVentana();

            if (anterior.maximizada)
                WindowState = WindowState.Maximized;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            if (!e.Cancel)
                GuardarVentana();
        }

        protected override void OnClosed(EventArgs e)
        {
            Application.Current.SessionEnding -= Aplicacion_SessionEnding;
            base.OnClosed(e);
        }

        /// <summary>Al apagar el equipo, Windows no avisa a la ventana de que se cierra.</summary>
        private void Aplicacion_SessionEnding(object sender, SessionEndingCancelEventArgs e) => GuardarVentana();

        private void GuardarVentana()
        {
            if (!IsLoaded)
                return;

            try
            {
                Rect sitio = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds;
                if (sitio.IsEmpty)
                    return;

                // Solo se cambia esto: lo demás del archivo se deja como esté. Se escribe aparte y se sustituye de
                // una vez, porque sin una configuración entera el programa no se abre.
                var json = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Archivos.RutaConfiguracion));
                json[nameof(Configuration.Configuration.ventana_principal)] = Newtonsoft.Json.Linq.JObject.FromObject(
                    new Configuration.Configuration.Ventana(sitio.Left, sitio.Top, sitio.Width, sitio.Height, WindowState == WindowState.Maximized));
                string temporal = Archivos.RutaConfiguracion + ".tmp";
                File.WriteAllText(temporal, json.ToString(Formatting.Indented), Encoding.UTF8);
                File.Move(temporal, Archivos.RutaConfiguracion, overwrite: true);
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se pudo guardar el sitio de la ventana en appsettings.json.");
            }
        }

        /// <summary>Ofrece recuperar las gestiones que quedaron a medias por un cuelgue o un apagón.</summary>
        public void RecuperarGestiones()
        {
            try
            {
                bool continuada = false;
                foreach (var pendiente in GestionPendiente.BuscarAbandonadas())
                {
                    if (continuada)
                    {
                        // Solo puede haber una en curso: por las demás se pregunta en el próximo arranque.
                        pendiente.Dispose();
                        continue;
                    }

                    var ventana = new RecuperarGestion(pendiente) { Owner = this };
                    Mensaje.MostrarConVelo(ventana);
                    switch (ventana.Decision)
                    {
                        case RecuperarGestion.Opcion.Continuar:
                            mainView!.ContinuarGestion(pendiente);
                            continuada = true;
                            break;
                        case RecuperarGestion.Opcion.Guardar:
                            mainView!.GuardarRecuperada(pendiente);
                            break;
                        case RecuperarGestion.Opcion.Descartar:
                            pendiente.Borrar();
                            break;
                        default:
                            pendiente.Dispose();
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "RecuperarGestiones");
                Mensaje.Error("No se ha podido recuperar la gestión en curso", ex);
            }
        }

        public AvisoActualizacion AvisoActualizacion => Cabecera.Aviso;

        private void DatosMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                datosView ??= new DatosView();
                MostrarVista(datosView);
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("DatosMenuItem_Click: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
        }

        private void SeguimientoMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                seguimientoView ??= new SeguimientoView();
                MostrarVista(seguimientoView);
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("SeguimientoMenuItem_Click: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
        }

        /// <summary>Con null, la pantalla sirve para añadir una gestión nueva.</summary>
        public void MostrarModificarGestion(Gestion? gestion)
        {
            try
            {
                MostrarVista(new ModificarGestionView(gestion));
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("MostrarModificarGestion: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
        }

        public void VolverAGestiones()
        {
            try
            {
                gestionUserControl ??= new Gestiones();
                MostrarVista(gestionUserControl);
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("VolverAGestiones: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
        }

        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                configuracionUserControl ??= new ConfiguracionUserControl();
                MostrarVista(configuracionUserControl);

                AjustarAnchoMinimo();
            }
            catch (Exception ex)
            {
                Logger.Error("ConfiguracionMenuItem_Click: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
            
        }

        private void GestionesMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                gestionUserControl ??= new Gestiones();
                MostrarVista(gestionUserControl);
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("GestionesMenuItem_Click: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
            
        }

        private void Inicio_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                mainView ??= new MainView();
                MostrarVista(mainView);
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("Inicio_Click: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido abrir la pantalla", ex);
            }
            
        }

        /// <summary>Configuración no se puede estrechar más de lo que necesitan sus campos.</summary>
        private void AjustarAnchoMinimo() => MinWidth = Math.Min(650 * Zoom.Escala, SystemParameters.WorkArea.Width);

        private void Zoom_Cambiado()
        {
            configuracionUserControl?.MostrarZoom();
            if (_vistaActual == configuracionUserControl)
                AjustarAnchoMinimo();

            if (_vistaActual == mainView && mainView != null)
            {
                UpdateLayout();
                mainView.AjustarVentana();
            }
        }

        private void MostrarVista(UIElement vista)
        {
            if (vista == _vistaActual)
                return;

            Grid.SetRow(vista, 1);
            if (_vistaActual != null)
                MainWindowGrid.Children.Remove(_vistaActual);

            MainWindowGrid.Children.Add(vista);
            _vistaActual = vista;
        }

        public void LoadConfiguration()
        {
            try
            {
                string jsonstring = File.ReadAllText(Archivos.RutaConfiguracion);
                Global.GlobalConfiguration = JsonConvert.DeserializeObject<Configuration.Configuration>(jsonstring);
                if (Global.GlobalConfiguration == null)
                    throw new Exception("Error al cargar la configuración.");

                this.Title = $"Contador de horas ({Global.GlobalConfiguration.usuario})";

                int fontSize;
                if (!Int32.TryParse((string)Global.GlobalConfiguration.fontsize, out fontSize))
                {
                    throw new Exception("El parámetro de configuración 'fontSize' no es un número válido.");
                }

                Zoom.Aplicar(fontSize);
            }
            catch (Exception ex)
            {
                Logger.Error("LoadConfiguration: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("El programa no se puede abrir", ex,
                    "La configuración (appsettings.json) no se puede leer. Corríjala y vuelva a abrir el programa.", "Cerrar");
                ArranqueCancelado = true;
            }
            

        }


        private void LoadConfigurationOrCreateDefault()
        {
            if (!File.Exists(Archivos.RutaConfiguracion))
            {
                CreateDefaultAppSettings();
            }

            LoadConfiguration();
        }

        private void CreateDefaultAppSettings()
        {
            var defaultConfig = new Configuration.Configuration
            {
                usuario = Environment.UserName,
                ruta_archivo_resultados = System.IO.Path.Combine("datos", "resultados.txt"),
                ruta_archivo_empresas = System.IO.Path.Combine("datos", "empresas.txt"),
                ruta_archivo_tipos = System.IO.Path.Combine("datos", "tipos.txt"),
                gestiones_recientes = 5,
                fontsize = "100",
                ventana_flotante = false,
                tamaño_gestion_en_curso = 0,
                posicion_gestion_en_curso = 0,
                encoding = 1252
            };

            File.WriteAllText(
                Archivos.RutaConfiguracion,
                JsonConvert.SerializeObject(defaultConfig, Formatting.Indented),
                Encoding.UTF8);

            // Si faltaba solo la configuración, los datos que ya hubiera no se tocan.
            // El archivo de resultados lo crea ComprobarYCargarArchivos.
            DataStore.EnsureFileExists(defaultConfig.ruta_archivo_empresas);
            DataStore.EnsureFileExists(defaultConfig.ruta_archivo_tipos);
        }

        public void ComprobarYCargarArchivos()
        {
            try
            {
                if(Global.GlobalConfiguration.ruta_archivo_empresas == "" || Global.GlobalConfiguration.ruta_archivo_empresas == null ||
                   Global.GlobalConfiguration.ruta_archivo_tipos == "" || Global.GlobalConfiguration.ruta_archivo_tipos == null)
                {
                    Mensaje.Mostrar("Falta la ruta del archivo de empresas o del de tipos", "Escríbala en Configuración.");
                    return;
                }

                if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_resultados))
                {
                    Archivos.EscribirLineas(Global.GlobalConfiguration.ruta_archivo_resultados, new[] { Gestion.Cabecera });
                }

                if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_empresas))
                {
                    Mensaje.Mostrar("No se encuentra el archivo de empresas", "Compruebe la ruta en Configuración.", ruta: Global.GlobalConfiguration.ruta_archivo_empresas);
                }
                else
                {
                    if (ValidadorArchivos.ErrorEmpresas(Global.GlobalConfiguration.ruta_archivo_empresas) is string error)
                    {
                        Mensaje.Mostrar("El programa no se puede abrir", error + " Corríjalo y vuelva a abrir el programa.",
                            ruta: Global.GlobalConfiguration.ruta_archivo_empresas, si: "Cerrar");
                        ArranqueCancelado = true;
                        return;
                    }

                    DataStore.Instance.Refresh(force: true);
                }

                if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_tipos))
                {
                    Mensaje.Mostrar("No se encuentra el archivo de tipos", "Compruebe la ruta en Configuración.", ruta: Global.GlobalConfiguration.ruta_archivo_tipos);
                }
                else
                {
                    if (ValidadorArchivos.ErrorTipos(Global.GlobalConfiguration.ruta_archivo_tipos) is string error)
                    {
                        Mensaje.Mostrar("El programa no se puede abrir", error + " Corríjalo y vuelva a abrir el programa.",
                            ruta: Global.GlobalConfiguration.ruta_archivo_tipos, si: "Cerrar");
                        ArranqueCancelado = true;
                        return;
                    }

                    DataStore.Instance.Refresh(force: true);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("ComprobarYCargarArchivos: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se han podido comprobar los archivos de datos", ex);
            }

            
        }
    }
}
