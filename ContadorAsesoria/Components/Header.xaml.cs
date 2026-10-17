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
            MarcarActivo(GestionesMenuItem);
            MainWindow.GestionesEvent.Invoke(sender,e);
        }

        private void Inicio_Click(object sender, RoutedEventArgs e)
        {
            MarcarActivo(InicioMenuItem);
            MainWindow.InicioEvent.Invoke(sender, e);
        }

        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            MarcarActivo(ConfiguracionMenuItem);
            MainWindow.ConfiguracionEvent.Invoke(sender, e);
        }

        private void DatosMenuItem_Click(object sender, RoutedEventArgs e)
        {
            MarcarActivo(DatosMenuItem);
            MainWindow.DatosEvent.Invoke(sender, e);
        }

        private void MarcarActivo(MenuItem activo)
        {
            InicioMenuItem.Tag = null;
            GestionesMenuItem.Tag = null;
            ConfiguracionMenuItem.Tag = null;
            DatosMenuItem.Tag = null;
            activo.Tag = "Active";
        }
    }
}
