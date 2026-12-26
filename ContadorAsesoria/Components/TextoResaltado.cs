using ContadorAsesoria.Model;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ContadorAsesoria.Components
{
    /// <summary>Nombre con las letras buscadas resaltadas. En la fila elegida van subrayadas.</summary>
    public sealed class TextoResaltado : TextBlock
    {
        private static readonly Brush Fondo = Congelar(Color.FromRgb(0xCF, 0xE4, 0xF8));

        public static readonly DependencyProperty NombreProperty = DependencyProperty.Register(
            nameof(Nombre), typeof(string), typeof(TextoResaltado), new PropertyMetadata(string.Empty, Cambiado));

        public string Nombre { get => (string)GetValue(NombreProperty); set => SetValue(NombreProperty, value); }

        /// <summary>Lo que se está buscando. Se pone en la lista y lo heredan sus filas.</summary>
        public static readonly DependencyProperty BuscadoProperty = DependencyProperty.RegisterAttached(
            "Buscado", typeof(string), typeof(TextoResaltado),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.Inherits, Cambiado));

        public static string GetBuscado(DependencyObject elemento) => (string)elemento.GetValue(BuscadoProperty);
        public static void SetBuscado(DependencyObject elemento, string valor) => elemento.SetValue(BuscadoProperty, valor);

        public static readonly DependencyProperty ElegidoProperty = DependencyProperty.Register(
            nameof(Elegido), typeof(bool), typeof(TextoResaltado), new PropertyMetadata(false, Cambiado));

        public bool Elegido { get => (bool)GetValue(ElegidoProperty); set => SetValue(ElegidoProperty, value); }

        private static void Cambiado(DependencyObject d, DependencyPropertyChangedEventArgs e) => (d as TextoResaltado)?.Escribir();

        private void Escribir()
        {
            string nombre = Nombre ?? string.Empty;
            Inlines.Clear();
            if (Buscador.Coincidencia(nombre, GetBuscado(this)) is not (int inicio, int longitud))
            {
                Inlines.Add(new Run(nombre));
                return;
            }

            var resaltado = new Run(nombre.Substring(inicio, longitud)) { FontWeight = FontWeights.Bold };
            if (Elegido)
                resaltado.TextDecorations = System.Windows.TextDecorations.Underline;
            else
                resaltado.Background = Fondo;

            Inlines.Add(new Run(nombre[..inicio]));
            Inlines.Add(resaltado);
            Inlines.Add(new Run(nombre[(inicio + longitud)..]));
        }

        private static Brush Congelar(Color color)
        {
            var pincel = new SolidColorBrush(color);
            pincel.Freeze();
            return pincel;
        }
    }
}
