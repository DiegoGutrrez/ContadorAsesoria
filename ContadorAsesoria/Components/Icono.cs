using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ContadorAsesoria.Components
{
    /// <summary>Icono dibujado en un cuadro de 24 x 24, con el color del texto que tenga alrededor.</summary>
    public sealed class Icono : FrameworkElement
    {
        private const double Cuadro = 24;

        public static readonly DependencyProperty DatosProperty = DependencyProperty.Register(
            nameof(Datos), typeof(Geometry), typeof(Icono), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Geometry? Datos { get => (Geometry?)GetValue(DatosProperty); set => SetValue(DatosProperty, value); }

        /// <summary>Solo las líneas, sin rellenar.</summary>
        public static readonly DependencyProperty TrazoProperty = DependencyProperty.Register(
            nameof(Trazo), typeof(bool), typeof(Icono), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool Trazo { get => (bool)GetValue(TrazoProperty); set => SetValue(TrazoProperty, value); }

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(Icono), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        protected override Size MeasureOverride(Size disponible) => new Size(
            double.IsInfinity(disponible.Width) ? Cuadro : Math.Min(Cuadro, disponible.Width),
            double.IsInfinity(disponible.Height) ? Cuadro : Math.Min(Cuadro, disponible.Height));

        protected override void OnRender(DrawingContext dibujo)
        {
            if (Datos == null)
                return;

            dibujo.PushTransform(new ScaleTransform(ActualWidth / Cuadro, ActualHeight / Cuadro));
            var lapiz = Trazo
                ? new Pen(Foreground, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }
                : null;
            dibujo.DrawGeometry(Trazo ? null : Foreground, lapiz, Datos);
            dibujo.Pop();
        }
    }
}
