using ContadorAsesoria.Model;
using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ContadorAsesoria.Views.Seguimiento
{
    /// <summary>Una gestión sobre la regla del día.</summary>
    public partial class FilaSeguimiento : UserControl
    {
        private const double Separacion = 8;

        /// <summary>La gestión tal y como está guardada.</summary>
        public Gestion Gestion { get; }

        public event EventHandler? Pulsada;

        public FilaSeguimiento(Gestion gestion)
        {
            InitializeComponent();
            Gestion = gestion;
            Mostrar(gestion);
        }

        private void Fila_Click(object sender, RoutedEventArgs e) => Pulsada?.Invoke(this, EventArgs.Empty);

        /// <summary>Pone los datos de la gestión, o de su copia mientras se modifica.</summary>
        public void Mostrar(Gestion gestion)
        {
            EmpresaText.Text = gestion.Empresa.Nombre;
            TipoText.Text = gestion.Tipo.Nombre;
            CobrarText.Text = gestion.Cobrar ? "Cobrar" : "No cobrar";
            TiempoText.Text = Gestion.ParsearTiempo(gestion.TiempoTotal) is TimeSpan tiempo ? Formato.TiempoCorto(tiempo) : "–";
            FilaBtn.ToolTip = string.IsNullOrWhiteSpace(gestion.Comentario) ? null : gestion.Comentario;
            AutomationProperties.SetName(FilaBtn, $"{EmpresaText.Text}, {TipoText.Text}, {Horario(gestion, gestion.FechaInicio.Date)}, {TiempoText.Text}, {CobrarText.Text}");
        }

        /// <summary>"9:30 a 11:05", con el día de lo que no sea del día que se está viendo.</summary>
        private static string Horario(Gestion gestion, DateTime dia)
        {
            string Hora(DateTime fecha) => fecha.Date == dia ? Formato.Hora(fecha) : Formato.DiaYHora(fecha);
            return $"{Hora(gestion.FechaInicio)} a {Hora(gestion.FechaFin)}";
        }

        /// <param name="ahora">Posición de la línea de la hora actual, que el horario no debe tapar. Null si no se ve.</param>
        public void Dibujar(Gestion gestion, DateTime dia, EscalaTiempos escala, double anchoNombre, double ancho, double? ahora)
        {
            NombreColumna.Width = new GridLength(anchoNombre);
            BarrasCanvas.Children.Clear();

            // La gestión puede empezar antes o terminar después de este día.
            double X(DateTime hora) => Math.Clamp(escala.Posicion(hora), 0, 1) * ancho;
            double inicio = X(gestion.FechaInicio), fin = Math.Max(inicio, X(gestion.FechaFin));
            var azul = (Brush)FindResource("AccentBrush");
            var relleno = gestion.Cobrar ? azul : (Brush)FindResource("NoCobrarBrush");

            var puntos = new TiemposEditables(gestion).EnOrden();
            if (puntos == null)
            {
                Barra(inicio, fin);
            }
            else
            {
                for (int i = 0; i < puntos.Count; i += 2)
                {
                    if (i > 0)
                    {
                        double pausa = X(puntos[i - 1].Valor!.Value);
                        Poner(new Rectangle { Width = X(puntos[i].Valor!.Value) - pausa, Height = 2, Fill = azul }, pausa, 27);
                    }
                    if (puntos[i + 1].Valor >= escala.Desde && puntos[i].Valor <= escala.Hasta)
                        Barra(X(puntos[i].Valor!.Value), X(puntos[i + 1].Valor!.Value));
                }
            }

            void Barra(double desde, double hasta) => Poner(new Rectangle
            {
                Width = Math.Max(5, hasta - desde), Height = 26, RadiusX = 3, RadiusY = 3, Fill = relleno, Stroke = azul, StrokeThickness = 2
            }, desde, 15);

            var horario = new TextBlock
            {
                Text = Horario(gestion, dia), FontSize = 14, Padding = new Thickness(4, 0, 4, 0), Background = Brushes.White,
                Foreground = (Brush)FindResource("MutedBrush"), FontFamily = FontFamily
            };
            System.Windows.Documents.Typography.SetNumeralAlignment(horario, FontNumeralAlignment.Tabular);
            horario.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            // A la derecha de la barra, salvo que no quepa o tape la línea de la hora actual.
            double largo = horario.DesiredSize.Width, derecha = fin + Separacion, izquierda = inicio - Separacion - largo;
            bool tapa = ahora is double linea && fin <= linea && derecha + largo > linea;
            if ((tapa || derecha + largo > ancho) && izquierda >= 0)
                derecha = izquierda;
            else if (tapa)
                derecha = ahora!.Value + Separacion;
            Poner(horario, Math.Min(derecha, Math.Max(0, ancho - largo)), 19);
        }

        private void Poner(UIElement elemento, double x, double y)
        {
            Canvas.SetLeft(elemento, x);
            Canvas.SetTop(elemento, y);
            BarrasCanvas.Children.Add(elemento);
        }
    }
}
