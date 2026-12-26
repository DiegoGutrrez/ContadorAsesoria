using ContadorAsesoria.Model;
using NLog;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Tamaño de la interfaz. Se cambia con Ctrl + y Ctrl - en cualquier ventana, y con Ctrl 0 vuelve al
    /// 100 %. Se guarda en "fontsize", que ya existía en appsettings.json.
    /// </summary>
    public static class Zoom
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly int[] Niveles = { 70, 80, 90, 100, 110, 125, 150, 175, 200 };

        public static int Porcentaje { get; private set; } = 100;

        public static double Escala => Porcentaje / 100.0;

        public static bool SePuedeAumentar => Porcentaje < Niveles[^1];

        public static bool SePuedeReducir => Porcentaje > Niveles[0];

        /// <summary>Lo atiende la ventana principal.</summary>
        public static Action? Cambiado;

        static Zoom() =>
            EventManager.RegisterClassHandler(typeof(Window), Keyboard.PreviewKeyDownEvent, new KeyEventHandler(Window_PreviewKeyDown));

        /// <summary>El de la configuración, al arrancar.</summary>
        public static void Aplicar(int porcentaje)
        {
            Porcentaje = Math.Clamp(porcentaje, Niveles[0], Niveles[^1]);
            Application.Current.Resources["EscalaInterfaz"] = new ScaleTransform(Escala, Escala);
            Cambiado?.Invoke();
        }

        public static void Aumentar() => Cambiar(Niveles.FirstOrDefault(n => n > Porcentaje, Porcentaje));

        public static void Reducir() => Cambiar(Niveles.LastOrDefault(n => n < Porcentaje, Porcentaje));

        private static void Cambiar(int porcentaje)
        {
            if (porcentaje == Porcentaje)
                return;

            Aplicar(porcentaje);
            try
            {
                Global.GlobalConfiguration.fontsize = porcentaje.ToString();
                Global.GlobalConfiguration.Guardar();
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se pudo guardar el tamaño de la interfaz en appsettings.json.");
            }
        }

        private static void Window_PreviewKeyDown(object sender, KeyEventArgs e) =>
            e.Handled = e.Handled || Atender(e.Key, Keyboard.Modifiers);

        /// <summary>True si la combinación de teclas es del zoom.</summary>
        public static bool Atender(Key tecla, ModifierKeys modificadores)
        {
            // Mayúsculas no molesta: en algunos teclados hace falta para el +.
            if ((modificadores & ~ModifierKeys.Shift) != ModifierKeys.Control)
                return false;

            switch (tecla)
            {
                case Key.OemPlus or Key.Add:
                    Aumentar();
                    return true;
                case Key.OemMinus or Key.Subtract:
                    Reducir();
                    return true;
                case Key.D0 or Key.NumPad0:
                    Cambiar(100);
                    return true;
                default:
                    return false;
            }
        }
    }
}
