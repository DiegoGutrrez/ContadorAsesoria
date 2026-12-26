using ContadorAsesoria.Model;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>
    /// Modifica una gestión guardada o añade una a mano.
    /// </summary>
    public partial class ModificarGestionView : UserControl
    {
        /// <summary>Las listas menguan hasta que la página quepa en la ventana, sin bajar del mínimo.</summary>
        private const double AltoLista = 280, AltoMinimoLista = 200;

        /// <summary>La gestión tal y como está guardada, o una vacía si se está añadiendo.</summary>
        private readonly Gestion _gestion;
        private readonly bool _nueva;

        /// <summary>La del catálogo que se llama como la de la gestión, si sigue estando.</summary>
        private readonly ICatalogo? _empresaInicial, _tipoInicial;

        /// <summary>Ya se ha hecho un clic sencillo en esta pantalla.</summary>
        private bool _pulsada;

        public ModificarGestionView(Gestion? gestion)
        {
            _nueva = gestion == null;
            _gestion = gestion ?? new Gestion { Usuario = Global.GlobalConfiguration.usuario };

            InitializeComponent();
            Pagina.Children.Remove(PiePanel);
            Regla.Pie = PiePanel;

            EmpresasListBox.Cargar(Global.EmpresasGlobal);
            TiposListBox.Cargar(Global.TiposGlobal);
            if (!_nueva)
            {
                _empresaInicial = EmpresasListBox.PorNombre(_gestion.Empresa.Nombre);
                _tipoInicial = TiposListBox.PorNombre(_gestion.Tipo.Nombre);
            }
            EmpresasListBox.Elegido = _empresaInicial;
            TiposListBox.Elegido = _tipoInicial;
            EmpresasListBox.ElegidoCambiado += (_, _) => MostrarEleccion();
            TiposListBox.ElegidoCambiado += (_, _) => MostrarEleccion();
            MostrarEleccion();

            comentarioTB.Text = _gestion.Comentario;
            Regla.Cargar(_gestion, _nueva ? DateTime.Today : null);
            CobrarCB.IsChecked = _gestion.Cobrar;

            if (_nueva)
            {
                TituloText.Text = "Añadir gestión";
                EliminarBtn.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// El segundo clic de quien abre la fila con doble clic, como se hacía antes, no debe pulsar nada
        /// de esta pantalla.
        /// </summary>
        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            if (!_pulsada && e.ClickCount > 1)
                e.Handled = true;
            else
                _pulsada = true;

            base.OnPreviewMouseDown(e);
        }

        // ------------------------------------------------------------
        //  Empresa y tipo
        // ------------------------------------------------------------

        /// <summary>
        /// La elegida en la lista. Mientras no se elija otra es la de la propia gestión, no la del catálogo:
        /// puede que ya no esté o que haya cambiado su NIF, y al guardar no puede cambiar lo guardado.
        /// </summary>
        private Empresa? EmpresaElegida =>
            EmpresasListBox.Elegido is Empresa empresa && empresa != _empresaInicial ? empresa
            : _nueva ? null : _gestion.Empresa;

        private Tipo? TipoElegido =>
            TiposListBox.Elegido is Tipo tipo && tipo != _tipoInicial ? tipo
            : _nueva ? null : _gestion.Tipo;

        private void MostrarEleccion()
        {
            EmpresaText.Text = EmpresaElegida?.Nombre ?? "Elija una empresa";
            TipoText.Text = TipoElegido?.Nombre ?? "Elija un tipo";
            GuardarBtn.IsEnabled = EmpresaElegida != null && TipoElegido != null;
        }

        private void empresaTB_TextChanged(object sender, TextChangedEventArgs e) =>
            EmpresasListBox.Buscar(empresaTB.Text, conservar: true);

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e) =>
            TiposListBox.Buscar(tipoTB.Text, conservar: true);

        private void CobrarCB_Changed(object sender, RoutedEventArgs e) => Regla.Cobrar = CobrarCB.IsChecked == true;

        private void CobrarCB_KeyDown(object sender, KeyEventArgs e)
        {
            // Verifica si la tecla presionada es Enter y el CheckBox tiene el foco
            if (e.Key == Key.Enter && CobrarCB.IsFocused)
                CobrarCB.IsChecked = !CobrarCB.IsChecked;
        }

        private void Pagina_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Si el panel ha bajado de línea, la página va a tener barra de todos modos.
            bool enUnaLinea = VisualTreeHelper.GetOffset(ResumenPanel).Y == 0;
            double alto = enUnaLinea
                ? Math.Clamp(EmpresasListBox.Height + PageScrollViewer.ActualHeight - Pagina.DesiredSize.Height, AltoMinimoLista, AltoLista)
                : AltoLista;
            EmpresasListBox.Height = TiposListBox.Height = alto;
        }

        // ------------------------------------------------------------
        //  Acciones
        // ------------------------------------------------------------

        private void GuardarBtn_Click(object sender, RoutedEventArgs e)
        {
            Empresa? empresa = EmpresaElegida;
            Tipo? tipo = TipoElegido;
            if (empresa == null || tipo == null)
                return;

            Gestion modificada = _gestion.CopiarParaEditar();
            modificada.Empresa = empresa;
            modificada.Tipo = tipo;
            modificada.Cobrar = CobrarCB.IsChecked == true;
            if (comentarioTB.Text != _gestion.Comentario)
                modificada.Comentario = comentarioTB.Text.Trim();

            if (Regla.Tiempos.AplicarA(modificada) != null)
            {
                Regla.MostrarError();
                return;
            }

            if (ArchivoResultados.Intentar("guardar", _nueva ? modificada.Agregar : modificada.GuardarCambios))
                Global.mainWindow.VolverAGestiones();
        }

        private void EliminarBtn_Click(object sender, RoutedEventArgs e) => PedirConfirmacion(true);

        private void NoEliminarBtn_Click(object sender, RoutedEventArgs e) => PedirConfirmacion(false);

        /// <summary>La pregunta sustituye al botón en el mismo sitio.</summary>
        private void PedirConfirmacion(bool pedir)
        {
            EliminarBtn.Visibility = pedir ? Visibility.Collapsed : Visibility.Visible;
            ConfirmacionPanel.Visibility = pedir ? Visibility.Visible : Visibility.Collapsed;
            (pedir ? NoEliminarBtn : EliminarBtn).Focus();
        }

        private void SiEliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivoResultados.Intentar("eliminar", _gestion.Eliminar))
                Global.mainWindow.VolverAGestiones();
        }

        private void VolverBtn_Click(object sender, RoutedEventArgs e) => Global.mainWindow.VolverAGestiones();

        private void CancelarBtn_Click(object sender, RoutedEventArgs e) => Global.mainWindow.VolverAGestiones();
    }
}
