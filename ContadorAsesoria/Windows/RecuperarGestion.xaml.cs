using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using System;
using System.Windows;
using System.Windows.Input;

namespace ContadorAsesoria.Windows
{
    /// <summary>
    /// Pregunta qué hacer con una gestión que quedó a medias. Cerrar la ventana sin elegir (Alt+F4) no
    /// pierde nada: se vuelve a preguntar en el próximo arranque.
    /// </summary>
    public partial class RecuperarGestion : Window
    {
        public enum Opcion { SinDecidir, Continuar, Guardar, Descartar }

        public Opcion Decision { get; private set; } = Opcion.SinDecidir;

        public RecuperarGestion(GestionPendiente pendiente)
        {
            InitializeComponent();

            bool enPausa = pendiente.EnPausaDesde != null;
            var gestion = pendiente.Gestion;
            string desde = gestion.FechaInicio.Date == DateTime.Today
                ? $"desde las {Formato.Hora(gestion.FechaInicio)}"
                : $"desde el {Formato.Dia(gestion.FechaInicio)} a las {Formato.Hora(gestion.FechaInicio)}";

            DetalleText.Text = $"{gestion.Empresa.Nombre}, {gestion.Tipo.Nombre}.\n" +
                $"Contados {Formato.DuracionEscrita(pendiente.Contado)}, {desde}{(enPausa ? ", y estaba en pausa" : "")}.";
            ContinuarBtn.ToolTip = enPausa
                ? "La abre en pausa, como estaba."
                : "Sigue contando desde ahora. El tiempo con el programa cerrado no se cuenta.";
            GuardarBtn.ToolTip = $"La da por terminada a las {Formato.Hora(pendiente.UltimoRegistro)}, con {Formato.Tiempo(pendiente.Contado)} contados.";
        }

        private void Continuar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Continuar);

        private void Guardar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Guardar);

        private void Descartar_Click(object sender, RoutedEventArgs e)
        {
            if (Mensaje.Mostrar("¿Descartar la gestión?", "Se borrará y no se podrá recuperar.", error: false,
                    si: "Sí, descartar", no: "No", dueña: this) == MessageBoxResult.Yes)
            {
                Elegir(Opcion.Descartar);
            }
        }

        private void Elegir(Opcion opcion)
        {
            Decision = opcion;
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
    }
}
