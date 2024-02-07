using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
using System.Windows.Forms;
using Microsoft.Win32;
using System.IO;
using System.Windows.Media.Media3D;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
using Newtonsoft.Json;

namespace ContadorAsesoria.Views.Configuracion
{
    /// <summary>
    /// Interaction logic for Configuracion.xaml
    /// </summary>
    public partial class ConfiguracionUserControl : System.Windows.Controls.UserControl
    {
        public ConfiguracionUserControl()
        {
            InitializeComponent();

            CargarConfiguración();
        }


        private void CargarConfiguración()
        {
            usuarioTB.Text = Global.GlobalConfiguration.usuario;
            resultadosTB.Text = Global.GlobalConfiguration.ruta_archivo_resultados;
            empresasTB.Text = Global.GlobalConfiguration.ruta_archivo_empresas;
            tiposTB.Text = Global.GlobalConfiguration.ruta_archivo_tipos;
            gestionesRecientesTB.Text = Global.GlobalConfiguration.gestiones_recientes.ToString();
        }

        private void examinarResultadosBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog();
            if (res != string.Empty)
            {
                resultadosTB.Text = res;
            }
        }

        private void examinarEmpresasBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog();
            if (res != string.Empty)
            {
                empresasTB.Text = res;
            }
        }

        private void examinarTiposBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog();
            if (res != string.Empty)
            {
                tiposTB.Text = res;
            }
        }


        private string AbrirFileDialog()
        {
            System.Windows.Forms.OpenFileDialog ofd = new System.Windows.Forms.OpenFileDialog();

            ofd.InitialDirectory = Directory.GetCurrentDirectory() + "\\" + resultadosTB.Text;
            ofd.Filter = "txt files (*.txt)|*.txt|All files (*.*)|*.*";
            ofd.FilterIndex = 2;

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                return ofd.FileName;
            }
            else
            {
                return string.Empty;
            }
        }


        

        private void cancelarBtn_Click(object sender, RoutedEventArgs e)
        {

        }

        private void guardarBtn_Click(object sender, RoutedEventArgs e)
        {
            SaveConfiguration();
        }

        private void SaveConfiguration()
        {
            if (int.TryParse(gestionesRecientesTB.Text, out int number))
            {
                if (number > 10)
                {
                    System.Windows.MessageBox.Show("El máximo de gestiones recientes es de 10.");
                    CargarConfiguración();
                    return;
                }
            }
            else
            {
                System.Windows.MessageBox.Show("No se ha introducido un número válido de gestiones recientes");
                CargarConfiguración();
                return;
            }

            Global.GlobalConfiguration.usuario = usuarioTB.Text;
            Global.GlobalConfiguration.ruta_archivo_resultados = resultadosTB.Text;
            Global.GlobalConfiguration.ruta_archivo_empresas = empresasTB.Text;
            Global.GlobalConfiguration.ruta_archivo_tipos = tiposTB.Text;
            Global.GlobalConfiguration.gestiones_recientes = number;


            string json = JsonConvert.SerializeObject(Global.GlobalConfiguration);

            string rutaArchivo = Directory.GetCurrentDirectory() + "\\appsettings.json";

            File.WriteAllText(rutaArchivo, json);

            System.Windows.MessageBox.Show("Configuración guardada.");
            CargarConfiguración();
        }


    }
}
