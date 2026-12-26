using System.Windows;
using System.Windows.Controls;

namespace ContadorAsesoria.Components
{
    /// <summary>Menú de secciones de la ventana principal.</summary>
    public partial class Header : UserControl
    {
        public Header()
        {
            InitializeComponent();

            // Un lector de pantalla elige la sección sin hacer clic. El clic también hace falta: con
            // Gestiones ya elegida, vuelve de Modificar a la lista.
            InicioMenuItem.Checked += Inicio_Click;
            GestionesMenuItem.Checked += GestionesMenuItem_Click;
            SeguimientoMenuItem.Checked += SeguimientoMenuItem_Click;
            ConfiguracionMenuItem.Checked += ConfiguracionMenuItem_Click;
            DatosMenuItem.Checked += DatosMenuItem_Click;
        }

        private void Inicio_Click(object sender, RoutedEventArgs e) => MainWindow.InicioEvent?.Invoke(sender, e);

        private void GestionesMenuItem_Click(object sender, RoutedEventArgs e) => MainWindow.GestionesEvent?.Invoke(sender, e);

        private void SeguimientoMenuItem_Click(object sender, RoutedEventArgs e) => MainWindow.SeguimientoEvent?.Invoke(sender, e);

        private void ConfiguracionMenuItem_Click(object sender, RoutedEventArgs e) => MainWindow.ConfiguracionEvent?.Invoke(sender, e);

        private void DatosMenuItem_Click(object sender, RoutedEventArgs e) => MainWindow.DatosEvent?.Invoke(sender, e);
    }
}
