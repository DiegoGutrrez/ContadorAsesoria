using System.Windows;
using System.Windows.Controls;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Cuadro de texto con una pista mientras está vacío y un ✕ para vaciarlo, que solo se ve al usarlo.
    /// </summary>
    [TemplatePart(Name = "PART_Limpiar", Type = typeof(Button))]
    public sealed class CampoTexto : TextBox
    {
        public static readonly DependencyProperty PistaProperty = DependencyProperty.Register(
            nameof(Pista), typeof(string), typeof(CampoTexto), new PropertyMetadata(string.Empty));

        public string Pista { get => (string)GetValue(PistaProperty); set => SetValue(PistaProperty, value); }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (GetTemplateChild("PART_Limpiar") is Button limpiar)
            {
                limpiar.Click += (_, _) =>
                {
                    Clear();
                    Focus();
                };
            }
        }
    }
}
