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

        /// <summary>Un día.</summary>
        private const int MaximoMinutosInactividad = 1440;

        /// <summary>Evita marcar cambios mientras se cargan los valores en los controles.</summary>
        private bool _cargando = false;


        public ConfiguracionUserControl()
        {
            InitializeComponent();

            versionTB.Text = typeof(App).Assembly.GetName().Version?.ToString(3);
            CargarConfiguración();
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
                inactividadTB.Text = Global.GlobalConfiguration.minutos_inactividad.ToString();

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

            if (!int.TryParse(inactividadTB.Text, out int inactividad)
                || inactividad != Global.GlobalConfiguration.minutos_inactividad) return true;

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

        /// <summary>
        /// Comprueba las rutas que han cambiado antes de guardarlas. Con un archivo que no vale, el
        /// programa no volvería a abrirse. Si falla, lo escrito se queda para poder corregirlo.
        /// </summary>
        private bool ComprobarRutas()
        {
            var config = Global.GlobalConfiguration;
            var rutas = new[]
            {
                (Nombre: "resultados", Nueva: resultadosTB.Text, Actual: config.ruta_archivo_resultados, Error: (Func<string, string?>)ValidadorArchivos.ErrorResultados),
                (Nombre: "empresas", Nueva: empresasTB.Text, Actual: config.ruta_archivo_empresas, Error: ValidadorArchivos.ErrorEmpresas),
                (Nombre: "tipos", Nueva: tiposTB.Text, Actual: config.ruta_archivo_tipos, Error: ValidadorArchivos.ErrorTipos)
            };

            foreach (var ruta in rutas.Where(r => r.Nueva != (r.Actual ?? "")))
            {
                string? error;
                try
                {
                    if (string.IsNullOrWhiteSpace(ruta.Nueva))
                        error = $"Falta la ruta del archivo de {ruta.Nombre}.";
                    else if (rutas.Any(r => r.Nombre != ruta.Nombre && !string.IsNullOrWhiteSpace(r.Nueva)
                                            && ValidadorArchivos.MismoArchivo(r.Nueva, ruta.Nueva)))
                        error = $"El archivo de {ruta.Nombre} no puede ser el mismo que otro de los archivos de datos.";
                    else if (File.Exists(ruta.Nueva))
                        error = ruta.Error(ruta.Nueva);
                    else if (MessageBox.Show($"No existe el archivo de {ruta.Nombre}:\n{ruta.Nueva}\n\n¿Crear uno nuevo, vacío?",
                                 "Archivo no encontrado", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
                    {
                        Archivos.EscribirLineas(ruta.Nueva, ruta.Nombre == "resultados" ? new[] { Gestion.Cabecera } : Array.Empty<string>());
                        error = null;
                    }
                    else
                        return false;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "ComprobarRutas");
                    error = $"No se puede usar el archivo de {ruta.Nombre}.\n{ex.Message}";
                }

                if (error != null)
                {
                    MessageBox.Show(error + "\n\nNo se ha guardado la configuración.", "Archivo no válido", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            return true;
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

            if (!int.TryParse(inactividadTB.Text, out int minutosInactividad) || minutosInactividad < 0 || minutosInactividad > MaximoMinutosInactividad)
            {
                MessageBox.Show($"Los minutos del aviso de inactividad tienen que ser un número entre 0 y {MaximoMinutosInactividad}. Con 0 no se avisa.");
                return;
            }

            if (!ComprobarRutas())
                return;

            Global.GlobalConfiguration.usuario = usuarioTB.Text;
            Global.GlobalConfiguration.ruta_archivo_resultados = resultadosTB.Text;
            Global.GlobalConfiguration.ruta_archivo_empresas = empresasTB.Text;
            Global.GlobalConfiguration.ruta_archivo_tipos = tiposTB.Text;
            Global.GlobalConfiguration.gestiones_recientes = number;
            Global.GlobalConfiguration.minutos_inactividad = minutosInactividad;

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
