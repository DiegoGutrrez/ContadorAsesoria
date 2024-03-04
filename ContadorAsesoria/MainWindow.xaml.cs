using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Views.Gestiones;
using ContadorAsesoria.Windows.Opciones;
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

        MainView mainView ;
        Gestiones gestionUserControl;
        ConfiguracionUserControl configuracionUserControl;


        public delegate void GestionesHandler(object sender, RoutedEventArgs e);
        public static GestionesHandler? GestionesEvent;

        public delegate void InicioHandler(object sender, RoutedEventArgs e);
        public static InicioHandler? InicioEvent;

        public delegate void ConfiguracionHandler(object sender, RoutedEventArgs e);
        public static ConfiguracionHandler? ConfiguracionEvent;


        public MainWindow()
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                Global.mainWindow = this;

                LoadConfiguration();

                ComprobarYCargarArchivos();

                GestionesEvent += GestionesMenuItem_Click;
                InicioEvent += Inicio_Click;
                ConfiguracionEvent += ConfiguracionMenuItem_Click;

                InitializeComponent();

                mainView = new MainView();
                Grid.SetRow(mainView, 1);
                MainWindowGrid.Children.Add(mainView);
            }
            catch (Exception ex)
            {
                Logger.Error("MainWindow contructor: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        public void MostrarAnadirEmpresa()
        {
            try
            {
                AñadirEmpresa añadirEmpresa = new AñadirEmpresa();
                añadirEmpresa.SetOwner(this);
                añadirEmpresa.ShowDialog();
            }
            catch (Exception ex)
            {
                Logger.Error("MostrarAnadirEmpresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void MostrarAnadirTipo()
        {
            try
            {
                AñadirTipo añadirTipo = new AñadirTipo();
                añadirTipo.SetOwner(this);
                añadirTipo.ShowDialog();
            }
            catch (Exception ex)
            {
                Logger.Error("MostrarAnadirTipo: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void MostrarEliminarEmpresa()
        {
            try
            {
                EliminarEmpresa eliminarEmpresa = new EliminarEmpresa();
                eliminarEmpresa.SetOwner(this);
                eliminarEmpresa.ShowDialog();
            }
            catch (Exception ex)
            {
                Logger.Error("MostrarEliminarEmpresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void MostrarEliminarTipo()
        {
            try
            {
                EliminarTipo eliminarTipo = new EliminarTipo();
                eliminarTipo.SetOwner(this);
                eliminarTipo.ShowDialog();
            }
            catch (Exception ex)
            {
                Logger.Error("MostrarEliminarTipo: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }




        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                configuracionUserControl = new ConfiguracionUserControl();
                Grid.SetRow(configuracionUserControl, 1);

                MainWindowGrid.Children.RemoveAt(1);
                MainWindowGrid.Children.Add(configuracionUserControl);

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
                gestionUserControl = new Gestiones();
                Grid.SetRow(gestionUserControl, 1);

                MainWindowGrid.Children.RemoveAt(1);
                MainWindowGrid.Children.Add(gestionUserControl);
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
                mainView = new MainView();
                Grid.SetRow(mainView, 1);
                MainWindowGrid.Children.RemoveAt(1);
                MainWindowGrid.Children.Add(mainView);
            }
            catch (Exception ex)
            {
                Logger.Error("Inicio_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        public void LoadConfiguration()
        {
            try
            {
                if (!File.Exists("appsettings.json"))
                {
                    MessageBox.Show("No se ha encontrado el archivo de configuración.", "Archivo no encontrado", MessageBoxButton.OK);

                    //this.Close();
                    App.Current.Shutdown();
                }
                string jsonstring = File.ReadAllText("appsettings.json");

                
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
                App.Current.Shutdown();
            }
            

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
                    using (StreamWriter writer = new StreamWriter(Global.GlobalConfiguration.ruta_archivo_resultados,false, Encoding.UTF8))
                    {
                        writer.WriteLine($"Usuario\tID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario\tPausas");
                    }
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
                        var dividido = empresa.Split("\t");
                        
                        if(dividido.Length != 3)
                        {
                            MessageBox.Show($"La línea {numLinea} del archivo de empresas no tiene 3 campos separados por tabuladores.");
                            this.Close();
                            return;
                        }

                        foreach(var campo in dividido)
                        {
                            if (String.IsNullOrWhiteSpace(campo))
                            {
                                MessageBox.Show($"En la línea {numLinea} del archivo de empresas hay un campo vacío.");
                                this.Close();
                                return;
                            }
                        }

                        numLinea++;
                    }

                    Global.EmpresasGlobal = Empresa.CargarEmpresasDesdeArchivo(Global.GlobalConfiguration.ruta_archivo_empresas);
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
                        var dividido = tipo.Split("\t");

                        if (dividido.Length != 2)
                        {
                            MessageBox.Show($"La línea {numLinea} del archivo de tipos no tiene 2 campos separados por tabuladores.");
                            this.Close();
                            return;
                        }

                        foreach (var campo in dividido)
                        {
                            if (String.IsNullOrWhiteSpace(campo))
                            {
                                MessageBox.Show($"En la línea {numLinea} del archivo de tipos hay un campo vacío.");
                                this.Close();
                                return;
                            }
                        }

                        numLinea++;
                    }

                    Global.TiposGlobal = Tipo.CargarTiposDesdeArchivo(Global.GlobalConfiguration.ruta_archivo_tipos);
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
