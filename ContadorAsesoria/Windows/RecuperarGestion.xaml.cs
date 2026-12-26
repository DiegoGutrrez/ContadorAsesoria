using ContadorAsesoria.Model;
using System;
using System.Windows;

namespace ContadorAsesoria.Windows
{
    /// <summary>
    /// Pregunta qué hacer con una gestión que quedó a medias. Cerrar la ventana sin elegir no
    /// pierde nada: se vuelve a preguntar en el próximo arranque.
    /// </summary>
    public partial class RecuperarGestion : Window
    {
        public enum Opcion { SinDecidir, Continuar, Guardar, Descartar }

        public Opcion Decision { get; private set; } = Opcion.SinDecidir;

        public RecuperarGestion(GestionPendiente pendiente)
        {
            InitializeComponent();

            string ultimaHora = pendiente.UltimoRegistro.ToString("HH:mm");
            EmpresaText.Text = pendiente.Gestion.Empresa.Nombre;
            TipoText.Text = pendiente.Gestion.Tipo.Nombre;
            FechasText.Text = $"Iniciada el {pendiente.Gestion.FechaInicio:dd/MM/yyyy} a las {pendiente.Gestion.FechaInicio:HH:mm}. " +
                              $"Último registro: {pendiente.UltimoRegistro:dd/MM/yyyy} a las {ultimaHora}" +
                              (pendiente.EnPausaDesde != null ? ", en pausa." : ".");
            TiempoText.Text = Gestion.FormatearTiempo(pendiente.Contado);
            ExplicacionText.Text =
                (pendiente.EnPausaDesde != null
                    ? "Continuar: la abre en pausa, como estaba."
                    : "Continuar: sigue contando desde ahora. El tiempo con el programa cerrado no se cuenta.") +
                $"\nGuardar: la da por terminada a las {ultimaHora}, con el tiempo de arriba.";
        }

        private void Continuar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Continuar);

        private void Guardar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Guardar);

        private void Descartar_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "La gestión se borrará y no se podrá recuperar. ¿Descartarla?", "Descartar gestión",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            {
                Elegir(Opcion.Descartar);
            }
        }

        private void Elegir(Opcion opcion)
        {
            Decision = opcion;
            Close();
        }
    }
}
