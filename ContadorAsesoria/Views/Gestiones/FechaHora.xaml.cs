using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>Fecha con calendario y hora escrita.</summary>
    public partial class FechaHora : UserControl
    {
        private static readonly string[] FormatosHora = { "H:mm:ss", "H:mm" };

        /// <summary>Ha cambiado la fecha o la hora, por el usuario o desde el código.</summary>
        public event EventHandler? Cambiado;

        public FechaHora() => InitializeComponent();

        /// <summary>Solo la fecha. Null si está vacía.</summary>
        public DateTime? Fecha
        {
            get => FechaDP.SelectedDate?.Date;
            set => FechaDP.SelectedDate = value?.Date;
        }

        /// <summary>Fecha y hora. Null si falta algo o la hora no se entiende.</summary>
        public DateTime? Valor
        {
            get => Fecha is DateTime fecha
                   && DateTime.TryParseExact(HoraTB.Text.Trim(), FormatosHora, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime hora)
                ? fecha + hora.TimeOfDay
                : null;
            set
            {
                Fecha = value;
                HoraTB.Text = value?.ToString("HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty;
            }
        }

        public void EscribirHora() => HoraTB.Focus();

        private void FechaDP_SelectedDateChanged(object? sender, SelectionChangedEventArgs e) => Cambiado?.Invoke(this, EventArgs.Empty);

        private void HoraTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            PistaText.Visibility = HoraTB.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            Cambiado?.Invoke(this, EventArgs.Empty);
        }
    }
}
