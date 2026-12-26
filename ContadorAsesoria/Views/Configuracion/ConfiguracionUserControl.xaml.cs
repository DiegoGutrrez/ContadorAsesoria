using ContadorAsesoria.Model;
using ContadorAsesoria.Services;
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

        /// <summary>Evita marcar cambios mientras se cargan los valores en los controles.</summary>
        private bool _cargando = false;


        public ConfiguracionUserControl()
        {
            InitializeComponent();

            versionTB.Text = Actualizador.VersionActual.ToString();
            CargarConfiguración();
        }

        private async void buscarActualizacionesBtn_Click(object sender, RoutedEventArgs e)
        {
            buscarActualizacionesBtn.IsEnabled = false;
            actualizacionTB.Text = "Buscando…";

            var resultado = await Global.mainWindow.BuscarActualizacionesAsync();
            actualizacionTB.Text = resultado switch
            {
                Actualizador.Resultado.AlDia => "Tiene la última versión.",
                Actualizador.Resultado.Descargada => $"Versión {Actualizador.VersionPendiente} lista para instalar.",
                Actualizador.Resultado.NoDisponible => "No disponible en la versión de desarrollo.",
                _ => "No se ha podido comprobar. Revise la conexión a Internet."
            };
            buscarActualizacionesBtn.IsEnabled = true;
        }


        private void CargarConfiguración()
        {
            _cargando = true;
            try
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
            finally
            {
                _cargando = false;
            }

            ActualizarBotones();
        }

        /// <summary>Habilita/deshabilita los botones según si hay cambios sin guardar.</summary>
        private void ActualizarBotones()
        {
            bool hayCambios = HayCambios();
            guardarBtn.IsEnabled = hayCambios;
            restablecerBtn.IsEnabled = hayCambios;
        }

        /// <summary>Compara el estado actual de los controles con la configuración guardada.</summary>
        private bool HayCambios()
        {
            if (usuarioTB.Text != (Global.GlobalConfiguration.usuario ?? "")) return true;
            if (resultadosTB.Text != (Global.GlobalConfiguration.ruta_archivo_resultados ?? "")) return true;
            if (empresasTB.Text != (Global.GlobalConfiguration.ruta_archivo_empresas ?? "")) return true;
            if (tiposTB.Text != (Global.GlobalConfiguration.ruta_archivo_tipos ?? "")) return true;

            if (!int.TryParse(gestionesRecientesTB.Text, out int recientes)
                || recientes != Global.GlobalConfiguration.gestiones_recientes) return true;

            if ((VentanaFlotanteCB.IsChecked == true) != Global.GlobalConfiguration.ventana_flotante) return true;

            if (TamañoCB.SelectedItem is ComboBoxItem tamaño
                && Int16.Parse(tamaño.Tag.ToString()) != Global.GlobalConfiguration.tamaño_gestion_en_curso) return true;

            if (PosicionCB.SelectedItem is ComboBoxItem posicion
                && Int16.Parse(posicion.Tag.ToString()) != Global.GlobalConfiguration.posicion_gestion_en_curso) return true;

            return false;
        }

        private void Campo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_cargando) return;
            ActualizarBotones();
        }

        private void examinarResultadosBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog(resultadosTB.Text);
            if (res != string.Empty)
            {
                resultadosTB.Text = res;
            }
        }

        private void examinarEmpresasBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog(empresasTB.Text);
            if (res != string.Empty)
            {
                empresasTB.Text = res;
            }
        }

        private void examinarTiposBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog(tiposTB.Text);
            if (res != string.Empty)
            {
                tiposTB.Text = res;
            }
        }


        private string AbrirFileDialog(string rutaActual)
        {
            System.Windows.Forms.OpenFileDialog ofd = new System.Windows.Forms.OpenFileDialog();

            ofd.InitialDirectory = string.IsNullOrWhiteSpace(rutaActual)
                ? Archivos.CarpetaAplicacion
                : System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(rutaActual));
            // Sin esto el diálogo cambia la carpeta de trabajo y las rutas relativas dejan de valer.
            ofd.RestoreDirectory = true;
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


        

        private void restablecerBtn_Click(object sender, RoutedEventArgs e)
        {
            // Descarta los cambios y vuelve a los valores guardados
            CargarConfiguración();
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

                File.WriteAllText(Archivos.RutaConfiguracion, json);

                DataStore.Instance.Refresh(force: true);
                MainView.UpdateUIEvent?.Invoke();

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
                if (comboBoxItem != null)
                    Debug.WriteLine(comboBoxItem.Tag.ToString());
            }

            if (_cargando) return;
            ActualizarBotones();
        }

        private void VentanaFlotanteCB_Checked(object sender, RoutedEventArgs e)
        {
            //TamañoCB.IsEnabled = true;
            PosicionCB.IsEnabled = true;
            PosicionCB.Foreground = Brushes.Black;
            PosicionTB.Foreground = Brushes.Black;

            if (_cargando) return;
            ActualizarBotones();
        }

        private void VentanaFlotanteCB_Unchecked(object sender, RoutedEventArgs e)
        {
            //TamañoCB.IsEnabled = false;
            PosicionCB.IsEnabled = false;
            PosicionCB.Foreground = Brushes.LightGray;
            PosicionTB.Foreground = Brushes.LightGray;

            if (_cargando) return;
            ActualizarBotones();
        }
    }
}
