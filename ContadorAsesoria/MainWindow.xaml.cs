using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Views.Gestiones;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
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
    public partial class MainWindow : Window
    {

        MainView mainView ;
        Gestiones gestionUserControl;
        ConfiguracionUserControl configuracionUserControl;

        public delegate void GestionesHandler(object sender, RoutedEventArgs e);
        public static GestionesHandler GestionesEvent;

        public delegate void InicioHandler(object sender, RoutedEventArgs e);
        public static InicioHandler InicioEvent;

        public delegate void ConfiguracionHandler(object sender, RoutedEventArgs e);
        public static ConfiguracionHandler ConfiguracionEvent;


        public MainWindow()
        {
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


        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e)
        {


            configuracionUserControl = new ConfiguracionUserControl();
            Grid.SetRow(configuracionUserControl, 1);

            MainWindowGrid.Children.RemoveAt(1);
            MainWindowGrid.Children.Add(configuracionUserControl);
        }

        private void GestionesMenuItem_Click(object sender, RoutedEventArgs e)
        {
            gestionUserControl = new Gestiones();
            Grid.SetRow(gestionUserControl, 1);

            MainWindowGrid.Children.RemoveAt(1);
            MainWindowGrid.Children.Add(gestionUserControl);
        }

        private void Inicio_Click(object sender, RoutedEventArgs e)
        {
            mainView = new MainView();
            Grid.SetRow(mainView, 1);
            MainWindowGrid.Children.RemoveAt(1);
            MainWindowGrid.Children.Add(mainView);
        }

        public void LoadConfiguration()
        {
            if (!File.Exists("appsettings.json"))
            {
                MessageBox.Show("No se ha encontrado el archivo de configuración.", "Archivo no encontrado", MessageBoxButton.OK);
            }
            string jsonstring = File.ReadAllText("appsettings.json");

            Global.GlobalConfiguration = JsonConvert.DeserializeObject<Configuration.Configuration>(jsonstring);
            //dynamic jsonobject = JsonConvert.DeserializeObject(jsonstring);



            this.Title = $"Contador de horas ({Global.GlobalConfiguration.usuario})";


            int fontSize;
            if (!Int32.TryParse((string)Global.GlobalConfiguration.fontsize, out fontSize))
            {
                throw new Exception("Error al parsear el parámetro de configuración 'fontSize'.");
            }

            //System.Windows.Application.Current.Resources.Remove("ControlFontSize");
            System.Windows.Application.Current.Resources.Add("ControlFontSizeHeader", (fontSize / 100.0) * 13);

        }

        public void ComprobarYCargarArchivos()
        {
            if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_empresas))
            {
                MessageBox.Show("No se han encontrado los datos de las empresas.", "Archivo no encontrado", MessageBoxButton.OK);
            }
            else
            {
                Global.EmpresasGlobal = Empresa.CargarEmpresasDesdeArchivo(Global.GlobalConfiguration.ruta_archivo_empresas);
            }
            if (!File.Exists(Global.GlobalConfiguration.ruta_archivo_tipos))
            {
                MessageBox.Show("No se han encontrado los datos de los tipos.", "Archivo no encontrado", MessageBoxButton.OK);
            }
            else
            {
                Global.TiposGlobal = Tipo.CargarTiposDesdeArchivo(Global.GlobalConfiguration.ruta_archivo_tipos);
            }
        }

        public void LoadTextSize(string size)
        {
            
        }
    }
}
