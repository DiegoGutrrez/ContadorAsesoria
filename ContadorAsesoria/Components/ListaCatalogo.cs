using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Lista de empresas o tipos que se filtra al escribir. Lo elegido (<see cref="Elegido"/>) puede no
    /// estar a la vista, porque no coincida con lo buscado, o no estar ya en el catálogo.
    /// </summary>
    public sealed class ListaCatalogo : ListBox
    {
        private List<ICatalogo> _todos = new();
        private ICatalogo? _elegido;
        private string _texto = string.Empty;

        /// <summary>La selección cambia al filtrar, no porque se haya elegido otra fila.</summary>
        private bool _filtrando;

        /// <summary>Ha cambiado <see cref="Elegido"/>, por el usuario o desde el código.</summary>
        public event EventHandler? ElegidoCambiado;

        /// <summary>Mensaje cuando no hay nada que mostrar.</summary>
        public static readonly DependencyProperty TextoVacioProperty = DependencyProperty.Register(
            nameof(TextoVacio), typeof(string), typeof(ListaCatalogo), new PropertyMetadata(string.Empty));

        public string TextoVacio { get => (string)GetValue(TextoVacioProperty); set => SetValue(TextoVacioProperty, value); }

        /// <summary>Muestra el NIF a la derecha. Solo para empresas.</summary>
        public static readonly DependencyProperty MostrarNifProperty = DependencyProperty.Register(
            nameof(MostrarNif), typeof(bool), typeof(ListaCatalogo), new PropertyMetadata(false));

        public bool MostrarNif { get => (bool)GetValue(MostrarNifProperty); set => SetValue(MostrarNifProperty, value); }

        /// <summary>La primera fila lleva escrito "Intro": es la que se elegirá al pulsarlo.</summary>
        public static readonly DependencyProperty IntroVisibleProperty = DependencyProperty.Register(
            nameof(IntroVisible), typeof(bool), typeof(ListaCatalogo), new PropertyMetadata(false));

        public bool IntroVisible { get => (bool)GetValue(IntroVisibleProperty); private set => SetValue(IntroVisibleProperty, value); }

        /// <summary>Lo que hay que mover el texto de la derecha para que se vea sin llegar al final de la barra horizontal.</summary>
        public static readonly DependencyProperty PosicionDerechaProperty = DependencyProperty.Register(
            nameof(PosicionDerecha), typeof(double), typeof(ListaCatalogo), new PropertyMetadata(0.0));

        public double PosicionDerecha { get => (double)GetValue(PosicionDerechaProperty); private set => SetValue(PosicionDerechaProperty, value); }

        private ScrollViewer? _barra;

        /// <summary>El campo de búsqueda elige la primera al pulsar Intro.</summary>
        public bool ConIntro { get; set; }

        /// <summary>Un clic en la fila elegida la deja sin elegir.</summary>
        public bool Desmarcable { get; set; }

        public ListaCatalogo()
        {
            // Para saber cuál es la primera fila (AlternationIndex = 0).
            AlternationCount = int.MaxValue;
            Loaded += (_, _) => MostrarElegido();
            AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, e) =>
            {
                _barra = (ScrollViewer)e.OriginalSource;
                PosicionDerecha = _barra.HorizontalOffset - _barra.ScrollableWidth;
            }));
        }

        /// <summary>Cambia el catálogo. Conserva lo buscado y, si sigue estando, lo elegido.</summary>
        public void Cargar(IEnumerable<ICatalogo> todos)
        {
            _todos = todos.ToList();
            var anterior = _elegido;
            _elegido = anterior == null ? null : _todos.Find(x => EsIgual(x.Abreviatura, anterior.Abreviatura));
            Filtrar();
            if (anterior != _elegido)
                ElegidoCambiado?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Muestra lo que coincide con el texto. Sin <paramref name="conservar"/> deja de estar elegido lo que
        /// lo estuviera y, si solo coincide una fila, queda elegida.
        /// </summary>
        public void Buscar(string texto, bool conservar)
        {
            _texto = texto;
            var anterior = _elegido;
            if (!conservar)
            {
                var filas = Buscador.Filtrar(_todos, texto);
                _elegido = texto.Trim().Length > 0 && filas.Count == 1 ? filas[0] : null;
            }

            Filtrar();
            if (anterior != _elegido)
                ElegidoCambiado?.Invoke(this, EventArgs.Empty);
        }

        public ICatalogo? Elegido
        {
            get => _elegido;
            set
            {
                if (_elegido == value)
                    return;

                _elegido = value;
                Marcar();
                MostrarElegido();
                ElegidoCambiado?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>Busca en todo el catálogo, sin mayúsculas ni minúsculas. Null si no está.</summary>
        public ICatalogo? PorNombre(string? nombre) => _todos.Find(x => EsIgual(x.Nombre, nombre));

        /// <summary>Si no hay nada elegido, elige la primera fila. Devuelve false si no hay ninguna.</summary>
        public bool ElegirPrimero()
        {
            if (Items.Count == 0)
                return false;

            Elegido = _elegido ?? (ICatalogo)Items[0];
            return true;
        }

        private void Filtrar()
        {
            _filtrando = true;
            ItemsSource = Buscador.Filtrar(_todos, _texto);
            _filtrando = false;
            TextoResaltado.SetBuscado(this, _texto);
            Marcar();
            MostrarElegido();
        }

        private void Marcar()
        {
            _filtrando = true;
            SelectedItem = _elegido != null && Items.Contains(_elegido) ? _elegido : null;
            _filtrando = false;
            IntroVisible = ConIntro && _elegido == null && _texto.Trim().Length > 0;
        }

        private void MostrarElegido()
        {
            if (Items.Count == 0 || !IsLoaded)
                return;

            // El principio de los nombres, aunque se hubiera movido la barra para leer el final de uno largo.
            _barra?.ScrollToLeftEnd();
            ScrollIntoView(SelectedItem ?? Items[0]);
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            if (_filtrando)
                return;

            // Ctrl + clic quita la selección de cualquier lista.
            if (SelectedItem == null && !Desmarcable)
                Marcar();
            else
                Elegido = SelectedItem as ICatalogo;
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);

            // En un nombre resaltado se pulsa el trozo de texto, que no es un elemento visual.
            var origen = e.OriginalSource as Visual ?? (e.OriginalSource as FrameworkContentElement)?.Parent as Visual;
            if (Desmarcable && origen != null && ContainerFromElement(this, origen) is ListBoxItem { IsSelected: true })
            {
                Elegido = null;
                e.Handled = true;
            }
        }

        private static bool EsIgual(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
