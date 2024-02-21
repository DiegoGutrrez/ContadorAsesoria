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

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Interaction logic for Header.xaml
    /// </summary>
    public partial class Header : UserControl
    {
        public Header()
        {
            InitializeComponent();
        }

        private void GestionesMenuItem_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.GestionesEvent.Invoke(sender,e);
        }

        private void Inicio_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.InicioEvent.Invoke(sender, e);
        }

        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.ConfiguracionEvent.Invoke(sender, e);
        }

        private void AñadirEmpresaItem_Click(object sender, RoutedEventArgs e)
        {
            Global.mainWindow.MostrarAnadirEmpresa();
        }

        private void AñadirTipoItem_Click(object sender, RoutedEventArgs e)
        {
            Global.mainWindow.MostrarAnadirTipo();
        }

        private void EliminarEmpresa_Click(object sender, RoutedEventArgs e)
        {
            Global.mainWindow.MostrarEliminarEmpresa();
        }

        private void EliminarTipo_Click(object sender, RoutedEventArgs e)
        {
            Global.mainWindow.MostrarEliminarTipo();
        }
    }
}
