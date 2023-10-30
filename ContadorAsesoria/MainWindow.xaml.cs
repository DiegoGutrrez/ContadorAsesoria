using ContadorAsesoria.Views;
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
        public MainWindow()
        {
            LoadConfiguration();
            
            InitializeComponent();

            MainView mainView = new MainView();
            Grid.SetRow(mainView, 1);
            MainWindowGrid.Children.Add(mainView);
        }


        public void LoadConfiguration()
        {
            string jsonstring = File.ReadAllText("appsettings.json");
            dynamic jsonobject = JsonConvert.DeserializeObject(jsonstring);



            this.Title = $"Contador de horas ({jsonobject.usuario})";


            int fontSize;
            if (!Int32.TryParse((string)jsonobject.fontSize, out fontSize))
            {
                throw new Exception("Error al parsear el parámetro de configuración 'fontSize'.");
            }

            //System.Windows.Application.Current.Resources.Remove("ControlFontSize");
            System.Windows.Application.Current.Resources.Add("ControlFontSizeHeader", (fontSize / 100.0) * 16);

        }

        public void LoadTextSize(string size)
        {
            
        }
    }
}
