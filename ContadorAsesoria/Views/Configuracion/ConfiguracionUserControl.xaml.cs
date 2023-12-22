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

namespace ContadorAsesoria.Views.Configuracion
{
    /// <summary>
    /// Interaction logic for Configuracion.xaml
    /// </summary>
    public partial class ConfiguracionUserControl : UserControl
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
        }

        private void explorarResultadosBtn_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                DialogResult result = dialog.ShowDialog();

                if (result == System.Windows.Forms.DialogResult.OK)
                {
                    string selectedPath = dialog.SelectedPath;
                    MessageBox.Show($"Ruta seleccionada: {selectedPath}");
                }
            }
        }
    }
}
