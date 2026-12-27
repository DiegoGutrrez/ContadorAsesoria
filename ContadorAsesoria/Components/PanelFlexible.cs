using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Coloca los elementos en fila y pasa a la línea siguiente los que no caben, repartiendo el ancho que
    /// sobra. Es el "flex-wrap" del diseño: en una ventana estrecha las columnas quedan una debajo de otra.
    /// </summary>
    public sealed class PanelFlexible : Panel
    {
        /// <summary>Ancho mínimo para estar en una línea con otros. Sin indicarlo, el del contenido.</summary>
        public static readonly DependencyProperty BaseProperty = DependencyProperty.RegisterAttached(
            "Base", typeof(double), typeof(PanelFlexible), new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        public static double GetBase(DependencyObject elemento) => (double)elemento.GetValue(BaseProperty);
        public static void SetBase(DependencyObject elemento, double valor) => elemento.SetValue(BaseProperty, valor);

        /// <summary>Hasta dónde se puede estrechar para no bajar de línea. Sin indicarlo, no se estrecha.</summary>
        public static readonly DependencyProperty MinimoProperty = DependencyProperty.RegisterAttached(
            "Minimo", typeof(double), typeof(PanelFlexible), new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        public static double GetMinimo(DependencyObject elemento) => (double)elemento.GetValue(MinimoProperty);
        public static void SetMinimo(DependencyObject elemento, double valor) => elemento.SetValue(MinimoProperty, valor);

        /// <summary>Parte del ancho sobrante que se queda. Con 0 no crece.</summary>
        public static readonly DependencyProperty CreceProperty = DependencyProperty.RegisterAttached(
            "Crece", typeof(double), typeof(PanelFlexible), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        public static double GetCrece(DependencyObject elemento) => (double)elemento.GetValue(CreceProperty);
        public static void SetCrece(DependencyObject elemento, double valor) => elemento.SetValue(CreceProperty, valor);

        public static readonly DependencyProperty EspacioHorizontalProperty = DependencyProperty.Register(
            nameof(EspacioHorizontal), typeof(double), typeof(PanelFlexible), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public double EspacioHorizontal { get => (double)GetValue(EspacioHorizontalProperty); set => SetValue(EspacioHorizontalProperty, value); }

        public static readonly DependencyProperty EspacioVerticalProperty = DependencyProperty.Register(
            nameof(EspacioVertical), typeof(double), typeof(PanelFlexible), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public double EspacioVertical { get => (double)GetValue(EspacioVerticalProperty); set => SetValue(EspacioVerticalProperty, value); }

        /// <summary>El ancho que nadie se queda va entre los elementos: el primero a la izquierda y el último a la derecha.</summary>
        public static readonly DependencyProperty SepararProperty = DependencyProperty.Register(
            nameof(Separar), typeof(bool), typeof(PanelFlexible), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));

        public bool Separar { get => (bool)GetValue(SepararProperty); set => SetValue(SepararProperty, value); }

        /// <summary>Ancho con el que todo está en una sola línea sin estrechar nada.</summary>
        public double AnchoEnUnaLinea => _elementos.Sum(e => e.Base) + EspacioHorizontal * Math.Max(0, _elementos.Count - 1);

        /// <summary>Ancho a partir del cual todo está en una sola línea, aunque sea estrechando.</summary>
        public double AnchoMinimoEnUnaLinea => _elementos.Sum(e => e.Minimo) + EspacioHorizontal * Math.Max(0, _elementos.Count - 1);

        private sealed record Elemento(UIElement Control, double Base, double Minimo, double Crece, bool AnchoPropio)
        {
            public double Ancho { get; set; } = Base;
        }

        private List<Elemento> _elementos = new();

        protected override Size MeasureOverride(Size disponible)
        {
            _elementos = InternalChildren.Cast<UIElement>().Where(c => c.Visibility != Visibility.Collapsed).Select(c =>
            {
                double ancho = GetBase(c);
                bool anchoPropio = double.IsNaN(ancho);
                if (anchoPropio)
                {
                    c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    // El ancho de un texto se redondea a píxeles: si es hacia abajo, se cortaría la última letra.
                    ancho = c.DesiredSize.Width + (c is TextBlock ? 1 : 0);
                }
                double minimo = GetMinimo(c);
                return new Elemento(c, ancho, double.IsNaN(minimo) ? ancho : minimo, GetCrece(c), anchoPropio);
            }).ToList();

            double anchoTotal = 0, alto = 0;
            foreach (var linea in Repartir(disponible.Width))
            {
                // El que cabe entero se queda medido sin límite. Con límite, si después crece (al pedir la
                // confirmación de eliminar, por ejemplo) no lo comunicaría y saldría cortado.
                foreach (var e in linea.Where(e => !e.AnchoPropio || e.Ancho < e.Base))
                    e.Control.Measure(new Size(e.Ancho, double.PositiveInfinity));
                anchoTotal = Math.Max(anchoTotal, linea.Sum(e => e.Ancho) + EspacioHorizontal * (linea.Count - 1));
                alto += linea.Max(e => e.Control.DesiredSize.Height) + (alto > 0 ? EspacioVertical : 0);
            }

            return new Size(Math.Min(anchoTotal, disponible.Width), alto);
        }

        protected override Size ArrangeOverride(Size final)
        {
            double y = 0;
            foreach (var linea in Repartir(final.Width))
            {
                double alto = linea.Max(e => e.Control.DesiredSize.Height);
                double sobra = final.Width - linea.Sum(e => e.Ancho) - EspacioHorizontal * (linea.Count - 1);
                double espacio = EspacioHorizontal + (Separar && linea.Count > 1 ? Math.Max(0, sobra) / (linea.Count - 1) : 0);
                double x = 0;
                foreach (var e in linea)
                {
                    e.Control.Arrange(new Rect(x, y, e.Ancho, alto));
                    x += e.Ancho + espacio;
                }
                y += alto + EspacioVertical;
            }

            return final;
        }

        private List<List<Elemento>> Repartir(double ancho)
        {
            var lineas = new List<List<Elemento>>();
            double ocupado = 0;
            foreach (var e in _elementos)
            {
                e.Ancho = e.Base;
                // La medida se redondea a píxeles: sin el margen, algo que cabe justo saltaría de línea.
                if (lineas.Count == 0 || ocupado + EspacioHorizontal + e.Minimo > ancho + 0.5)
                {
                    lineas.Add(new List<Elemento>());
                    ocupado = -EspacioHorizontal;
                }
                lineas[^1].Add(e);
                ocupado += EspacioHorizontal + e.Minimo;
            }

            if (double.IsInfinity(ancho))
                return lineas;

            foreach (var linea in lineas)
            {
                double sobra = ancho - linea.Sum(e => e.Base) - EspacioHorizontal * (linea.Count - 1);
                double crece = linea.Sum(e => e.Crece);
                double estrecha = linea.Sum(e => e.Base - e.Minimo);
                if (sobra < 0 && linea.Count == 1)
                    linea[0].Ancho = ancho;
                else if (sobra < 0 && estrecha > 0)
                    linea.ForEach(e => e.Ancho += Math.Max(sobra, -estrecha) * (e.Base - e.Minimo) / estrecha);
                else if (sobra > 0 && crece > 0)
                    linea.ForEach(e => e.Ancho += sobra * e.Crece / Math.Max(1, crece));
            }

            return lineas;
        }
    }
}
