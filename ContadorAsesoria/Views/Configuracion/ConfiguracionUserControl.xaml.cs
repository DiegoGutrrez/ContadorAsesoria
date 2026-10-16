using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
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
using System.Diagnostics;
using MessageBox = System.Windows.MessageBox;
using NLog;

namespace ContadorAsesoria.Views.Configuracion
{
    /// <summary>
    /// Interaction logic for Configuracion.xaml
    /// </summary>
    public partial class ConfiguracionUserControl : System.Windows.Controls.UserControl
    {

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();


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

            if (Global.GlobalConfiguration.ventana_flotante)
            {
                PosicionCB.IsEnabled = true;
                PosicionCB.Foreground = Brushes.Black;
                PosicionTB.Foreground = Brushes.Black;
            }
            else
            {
                PosicionCB.IsEnabled = false;
                PosicionCB.Foreground = Brushes.LightGray;
                PosicionTB.Foreground = Brushes.LightGray;
            }


            VentanaFlotanteCB.IsChecked = Global.GlobalConfiguration.ventana_flotante;
            TamañoCB.SelectedIndex = Global.GlobalConfiguration.tamaño_gestion_en_curso;
            PosicionCB.SelectedIndex = Global.GlobalConfiguration.posicion_gestion_en_curso;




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

            Global.GlobalConfiguration.ventana_flotante = VentanaFlotanteCB.IsChecked.Value;

            try
            {
                var selectedTamaño = TamañoCB.SelectedItem as ComboBoxItem;
                Global.GlobalConfiguration.tamaño_gestion_en_curso = Int16.Parse(selectedTamaño.Tag.ToString());

                var selectedPosicion = PosicionCB.SelectedItem as ComboBoxItem;
                Global.GlobalConfiguration.posicion_gestion_en_curso = Int16.Parse(selectedPosicion.Tag.ToString());

                Global.GlobalConfiguration.ventana_flotante = VentanaFlotanteCB.IsChecked.Value;



                string json = JsonConvert.SerializeObject(Global.GlobalConfiguration);

                string rutaArchivo = Directory.GetCurrentDirectory() + "\\appsettings.json";

                File.WriteAllText(rutaArchivo, json);

                DataStore.Instance.Refresh(force: true);
                MainView.UpdateUIEvent?.Invoke();

                System.Windows.MessageBox.Show("Configuración guardada.");
                CargarConfiguración();
            }
            catch(Exception ex)
            {
                Logger.Error("SaveConfiguration: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al guardar la configuración.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            

            
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            System.Windows.Controls.ComboBox? comboBox = sender as System.Windows.Controls.ComboBox;

            if (comboBox != null)
            {
                ComboBoxItem? comboBoxItem = comboBox.SelectedItem as ComboBoxItem;
                Debug.WriteLine(comboBoxItem.Tag.ToString());
                 
            }
        }

        private void VentanaFlotanteCB_Checked(object sender, RoutedEventArgs e)
        {
            //TamañoCB.IsEnabled = true;
            PosicionCB.IsEnabled = true;
            PosicionCB.Foreground = Brushes.Black;
            PosicionTB.Foreground = Brushes.Black;
        }

        private void VentanaFlotanteCB_Unchecked(object sender, RoutedEventArgs e)
        {
            //TamañoCB.IsEnabled = false;
            PosicionCB.IsEnabled = false;
            PosicionCB.Foreground = Brushes.LightGray;
            PosicionTB.Foreground = Brushes.LightGray;
        }
    }
}
