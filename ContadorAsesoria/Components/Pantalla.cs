using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;

namespace ContadorAsesoria.Components
{
    public static class Pantalla
    {
        /// <summary>
        /// Zona libre de una pantalla en unidades de WPF: Windows la da en píxeles, que no son lo mismo con la
        /// pantalla ampliada al 125 %. Sin indicar pantalla, la de la ventana.
        /// </summary>
        public static Rect ZonaDeTrabajo(Window ventana, Screen? pantalla = null)
        {
            var zona = (pantalla ?? Screen.FromHandle(new WindowInteropHelper(ventana).Handle)).WorkingArea;
            var escala = PresentationSource.FromVisual(ventana)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            return new Rect(escala.Transform(new System.Windows.Point(zona.Left, zona.Top)), escala.Transform(new System.Windows.Point(zona.Right, zona.Bottom)));
        }
    }
}
