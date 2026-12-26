using ContadorAsesoria.Model;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Hora escrita de un punto de la regla de tiempos. Muestra hh:mm y, al entrar a modificarla, también
    /// los segundos si los tiene, para no perderlos sin querer.
    /// </summary>
    public sealed class CampoHora : TextBox
    {
        private readonly TiemposEditables _tiempos;
        private bool _poniendo;

        public TiemposEditables.Punto Punto { get; }

        /// <summary>El usuario ha escrito otra hora, correcta o no.</summary>
        public event EventHandler? Escrita;

        /// <summary>Lo escrito no es una hora.</summary>
        public static readonly DependencyProperty IncorrectaProperty = DependencyProperty.Register(
            nameof(Incorrecta), typeof(bool), typeof(CampoHora), new PropertyMetadata(false));

        public bool Incorrecta { get => (bool)GetValue(IncorrectaProperty); private set => SetValue(IncorrectaProperty, value); }

        public CampoHora(TiemposEditables tiempos, TiemposEditables.Punto punto)
        {
            _tiempos = tiempos;
            Punto = punto;
            Mostrar();
        }

        /// <summary>Pone la hora del punto. Lo que no se entiende se deja escrito para corregirlo.</summary>
        public void Mostrar()
        {
            if (Punto.Valor is not DateTime valor)
                return;

            Incorrecta = false;
            string texto = IsKeyboardFocused ? Formato.HoraExacta(valor) : Formato.Hora(valor);
            if (Text == texto)
                return;

            _poniendo = true;
            Text = texto;
            _poniendo = false;
        }

        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);
            if (_poniendo)
                return;

            Incorrecta = !_tiempos.Escribir(Punto, Text) && Text.Trim().Length > 0;
            Escrita?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            Mostrar();
            SelectAll();
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            Mostrar();
        }

        /// <summary>El primer clic selecciona toda la hora, para escribir otra encima.</summary>
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (!IsKeyboardFocusWithin)
            {
                e.Handled = true;
                Focus();
            }
            base.OnPreviewMouseLeftButtonDown(e);
        }
    }
}
