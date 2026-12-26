using ContadorAsesoria.Model;
using System;
using System.Windows;
using System.Windows.Input;

namespace ContadorAsesoria.Windows
{
    /// <summary>
    /// Pregunta qué hacer con el tiempo contado mientras no se usaba el equipo. Cerrar la ventana
    /// sin elegir lo cuenta, que es lo que ya marcaba el cronómetro.
    /// </summary>
    public partial class AvisoAusencia : Window
    {
        public enum Opcion { Contar, Descontar, Finalizar }

        public Opcion Decision { get; private set; } = Opcion.Contar;

        public AvisoAusencia(Gestion gestion, Ausencia ausencia)
        {
            InitializeComponent();

            string duracion = Formato.DuracionEscrita(ausencia.Duracion);
            string rato = ausencia.Desde.Date == ausencia.Hasta.Date
                ? $"de {Formato.Hora(ausencia.Desde)} a {Formato.Hora(ausencia.Hasta)}"
                : $"del {Formato.DiaYHora(ausencia.Desde)} al {Formato.DiaYHora(ausencia.Hasta)}";
            string hasta = Formato.Hora(ausencia.Desde);

            TituloText.Text = $"El equipo ha estado {duracion} sin usar. {(duracion.StartsWith("1 ") && !duracion.Contains(" y ") ? "¿Se cuenta?" : "¿Se cuentan?")}";
            DetalleText.Text = $"{gestion.Empresa.Nombre}, {rato}.\nSi finaliza, se guarda hasta las {hasta}.";
            FinalizarBtn.ToolTip = $"La guarda terminada a las {hasta}, con {Formato.Tiempo(ausencia.Contado)} contados.";
        }

        private void Descontar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Descontar);

        private void Contar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Contar);

        private void Finalizar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Finalizar);

        private void Elegir(Opcion opcion)
        {
            Decision = opcion;
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
    }
}
