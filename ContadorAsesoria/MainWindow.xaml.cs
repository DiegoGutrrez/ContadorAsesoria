using ContadorAsesoria.Model;
using ContadorAsesoria.Services;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Views.Datos;
using ContadorAsesoria.Views.Gestiones;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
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
using System.Windows.Threading;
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

                GestionesEvent += GestionesMenuItem_Click;
                InicioEvent += Inicio_Click;
                ConfiguracionEvent += ConfiguracionMenuItem_Click;
                DatosEvent += DatosMenuItem_Click;

                InitializeComponent();

                mainView = new MainView();
                MostrarVista(mainView);

                Loaded += (_, _) => IniciarBusquedaActualizaciones();
            }
            catch (Exception ex)
            {
                Logger.Error("MainWindow contructor: " + ex.Message + "\n" + ex.StackTrace);
                ArranqueCancelado = true;
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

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
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void MostrarModificarGestion(Gestion gestion)
        {
            try
            {
                MostrarVista(new ModificarGestionView(gestion));
                this.MinWidth = 0;
            }
            catch (Exception ex)
            {
                Logger.Error("MostrarModificarGestion: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                configuracionUserControl ??= new ConfiguracionUserControl();
                MostrarVista(configuracionUserControl);

                this.MinWidth = 650;
            }
            catch (Exception ex)
            {
                Logger.Error("ConfiguracionMenuItem_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        private void MostrarVista(UIElement vista)
        {
            Grid.SetRow(vista, 1);
            if (_vistaActual != null)
                MainWindowGrid.Children.Remove(_vistaActual);

            MainWindowGrid.Children.Add(vista);
            _vistaActual = vista;
        }

        // ------------------------------------------------------------
        //  Actualizaciones
        // ------------------------------------------------------------

        private void IniciarBusquedaActualizaciones()
        {
            if (!Actualizador.PuedeActualizarse)
                return;

            // Hay quien deja el programa abierto varios días.
            var temporizador = new DispatcherTimer { Interval = TimeSpan.FromHours(6) };
            temporizador.Tick += async (_, _) => await BuscarActualizacionesAsync();
            temporizador.Start();
            _ = BuscarActualizacionesAsync();
        }

        /// <summary>Busca y descarga en segundo plano; si hay versión nueva, muestra el aviso.</summary>
        public async Task<Actualizador.Resultado> BuscarActualizacionesAsync()
        {
            var resultado = await Actualizador.ComprobarAsync();
            if (resultado == Actualizador.Resultado.Descargada)
            {
                ActualizacionTB.Text = $"La versión {Actualizador.VersionPendiente} está lista. Se instalará al cerrar el programa.";
                ActualizacionPanel.Visibility = Visibility.Visible;
            }

            return resultado;
        }

        private void ReiniciarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Actualizador.LanzarInstalacion(reiniciar: true))
            {
                Application.Current.Shutdown();
                return;
            }

            MessageBox.Show(
                "Windows no ha permitido ejecutar la versión nueva. Puede seguir usando la actual con normalidad.",
                "Actualización", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void OcultarActualizacionBtn_Click(object sender, RoutedEventArgs e)
        {
            ActualizacionPanel.Visibility = Visibility.Collapsed;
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

                System.Windows.Application.Current.Resources.Add("ControlFontSizeHeader", (fontSize / 100.0) * 13);
            }
            catch (Exception ex)
            {
                Logger.Error("LoadConfiguration: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al cargar la configuración.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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

        //TODO: Comprobar que el archivo tiene el formato bien y se pueden leer los datos
        public void ComprobarYCargarArchivos()
        {
            try
            {
                if(Global.GlobalConfiguration.ruta_archivo_empresas == "" || Global.GlobalConfiguration.ruta_archivo_empresas == null ||
                   Global.GlobalConfiguration.ruta_archivo_tipos == "" || Global.GlobalConfiguration.ruta_archivo_tipos == null)
                {
                    MessageBox.Show("Hay al menos una ruta de la configuración que no se ha especificado.");
                    return;
                }

                if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_resultados))
                {
                    Archivos.EscribirLineas(Global.GlobalConfiguration.ruta_archivo_resultados, new[] { Gestion.Cabecera });
                }

                if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_empresas))
                {
                    MessageBox.Show("No se han encontrado los datos de las empresas.", "Archivo no encontrado", MessageBoxButton.OK);
                }
                else
                {
                    var empresasLeidas = File.ReadAllLines(Global.GlobalConfiguration.ruta_archivo_empresas);
                    
                    int numLinea = 1;
                    foreach(var empresa in empresasLeidas)
                    {
                        if (empresa.Length == 0)
                        {
                            numLinea++;
                            continue;
                        }

                        var dividido = empresa.Split("\t");
                        
                        if(dividido.Length != 3)
                        {
                            MessageBox.Show($"La línea {numLinea} del archivo de empresas no tiene 3 campos separados por tabuladores.");
                            ArranqueCancelado = true;
                            return;
                        }

                        foreach(var campo in dividido)
                        {
                            if (String.IsNullOrWhiteSpace(campo))
                            {
                                MessageBox.Show($"En la línea {numLinea} del archivo de empresas hay un campo vacío.");
                                ArranqueCancelado = true;
                                return;
                            }
                        }

                        numLinea++;
                    }

                    DataStore.Instance.Refresh(force: true);
                }

                if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_tipos))
                {
                    MessageBox.Show("No se han encontrado los datos de los tipos.", "Archivo no encontrado", MessageBoxButton.OK);
                }
                else
                {
                    var tiposLeidos = File.ReadAllLines(Global.GlobalConfiguration.ruta_archivo_tipos);

                    int numLinea = 1;
                    foreach (var tipo in tiposLeidos)
                    {
                        if (tipo.Length == 0)
                        {
                            numLinea++;
                            continue;
                        }

                        var dividido = tipo.Split("\t");

                        if (dividido.Length != 2)
                        {
                            MessageBox.Show($"La línea {numLinea} del archivo de tipos no tiene 2 campos separados por tabuladores.");
                            ArranqueCancelado = true;
                            return;
                        }

                        foreach (var campo in dividido)
                        {
                            if (String.IsNullOrWhiteSpace(campo))
                            {
                                MessageBox.Show($"En la línea {numLinea} del archivo de tipos hay un campo vacío.");
                                ArranqueCancelado = true;
                                return;
                            }
                        }

                        numLinea++;
                    }

                    DataStore.Instance.Refresh(force: true);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("ComprobarYCargarArchivos: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al comprobar los archivos de tipos y empresas\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            
        }
    }
}
