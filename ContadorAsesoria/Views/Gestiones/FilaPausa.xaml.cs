using System;
using System.Windows;
using System.Windows.Controls;

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>Inicio y fin de una pausa, con el botón para quitarla.</summary>
    public partial class FilaPausa : UserControl
    {
        public event EventHandler? Cambiado;
        public event EventHandler? Quitar;

        public FilaPausa()
        {
            InitializeComponent();
            InicioFH.Cambiado += (_, _) => Cambiado?.Invoke(this, EventArgs.Empty);
            FinFH.Cambiado += (_, _) => Cambiado?.Invoke(this, EventArgs.Empty);
        }

        private void QuitarBtn_Click(object sender, RoutedEventArgs e) => Quitar?.Invoke(this, EventArgs.Empty);
    }
}
