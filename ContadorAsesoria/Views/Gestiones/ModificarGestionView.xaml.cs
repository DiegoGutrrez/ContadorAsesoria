using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>
    /// Interaction logic for ModificarGestionView.xaml
    /// </summary>
    public partial class ModificarGestionView : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly Gestion _gestion;

        /// <summary>Evita reaccionar a eventos mientras se crean los controles.</summary>
        private readonly bool _listo;

        public ModificarGestionView(Gestion gestion)
        {
            _gestion = gestion;

            InitializeComponent();
            _listo = true;

            // Al asignar el texto se filtran las listas (TextChanged).
            empresaTB.Text = gestion.Empresa.Nombre;
            tipoTB.Text = gestion.Tipo.Nombre;
            FiltrarEmpresas();
            FiltrarTipos();

            FechaInicioTB.Text = gestion.FechaInicio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            HoraInicioTB.Text = gestion.FechaInicio.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            FechaFinTB.Text = gestion.FechaFin.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            HoraFinTB.Text = gestion.FechaFin.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

            CobrarCB.IsChecked = gestion.Cobrar;
            comentarioTB.Text = gestion.Comentario;
        }

        // ------------------------------------------------------------
        //  Filtros y selección
        // ------------------------------------------------------------

        private void FiltrarEmpresas()
        {
            EmpresasListBox.ItemsSource = Global.EmpresasGlobal
                .Where(e => Coincide(e.Abreviatura, e.Nombre, empresaTB.Text))
                .ToList();
            ActualizarGuardarBtn();
        }

        private void FiltrarTipos()
        {
            TiposListBox.ItemsSource = Global.TiposGlobal
                .Where(t => Coincide(t.Abreviatura, t.Nombre, tipoTB.Text))
                .ToList();
            ActualizarGuardarBtn();
        }

        private static bool Coincide(string abreviatura, string nombre, string filtro) =>
            (abreviatura + " " + nombre).Contains(filtro, StringComparison.OrdinalIgnoreCase);

        private static bool EsIgual(string? a, string? b) =>
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Empresa marcada en la lista, la única que pasa el filtro o la que coincide exactamente
        /// con lo escrito. Si la empresa original ya no está en el catálogo, se conserva la de la gestión.
        /// </summary>
        private Empresa? ObtenerEmpresa()
        {
            if (EmpresasListBox.SelectedItem is Empresa seleccionada)
                return seleccionada;
            if (EmpresasListBox.Items.Count == 1)
                return EmpresasListBox.Items[0] as Empresa;

            string texto = empresaTB.Text;
            if (string.IsNullOrWhiteSpace(texto))
                return null;

            return Global.EmpresasGlobal.FirstOrDefault(e => EsIgual(e.Abreviatura, texto) || EsIgual(e.Nombre, texto))
                ?? (EsIgual(_gestion.Empresa.Nombre, texto) ? _gestion.Empresa : null);
        }

        private Tipo? ObtenerTipo()
        {
            if (TiposListBox.SelectedItem is Tipo seleccionado)
                return seleccionado;
            if (TiposListBox.Items.Count == 1)
                return TiposListBox.Items[0] as Tipo;

            string texto = tipoTB.Text;
            if (string.IsNullOrWhiteSpace(texto))
                return null;

            return Global.TiposGlobal.FirstOrDefault(t => EsIgual(t.Abreviatura, texto) || EsIgual(t.Nombre, texto))
                ?? (EsIgual(_gestion.Tipo.Nombre, texto) ? _gestion.Tipo : null);
        }

        /// <summary>
        /// Habilita "Guardar" solo cuando hay una empresa y un tipo resueltos.
        /// </summary>
        private void ActualizarGuardarBtn()
        {
            GuardarBtn.IsEnabled = ObtenerEmpresa() != null && ObtenerTipo() != null;
        }

        private void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_listo)
                ActualizarGuardarBtn();
        }

        private void empresaTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_listo) return;
            MostrarBotonLimpiar(empresaClearBtn, empresaTB);
            FiltrarEmpresas();
        }

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_listo) return;
            MostrarBotonLimpiar(tipoClearBtn, tipoTB);
            FiltrarTipos();
        }

        private void comentarioTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_listo) return;
            MostrarBotonLimpiar(comentarioClearBtn, comentarioTB);
        }

        private static void MostrarBotonLimpiar(Button boton, TextBox texto)
        {
            boton.Visibility = string.IsNullOrEmpty(texto.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void empresaClearBtn_Click(object sender, RoutedEventArgs e)
        {
            empresaTB.Clear();
            empresaTB.Focus();
        }

        private void tipoClearBtn_Click(object sender, RoutedEventArgs e)
        {
            tipoTB.Clear();
            tipoTB.Focus();
        }

        private void comentarioClearBtn_Click(object sender, RoutedEventArgs e)
        {
            comentarioTB.Clear();
            comentarioTB.Focus();
        }

        private void CobrarCB_KeyDown(object sender, KeyEventArgs e)
        {
            // Verifica si la tecla presionada es Enter y el CheckBox tiene el foco
            if (e.Key == Key.Enter && CobrarCB.IsFocused)
                CobrarCB.IsChecked = !CobrarCB.IsChecked;
        }

        // ------------------------------------------------------------
        //  Acciones
        // ------------------------------------------------------------

        private void GuardarBtn_Click(object sender, RoutedEventArgs e)
        {
            Empresa? empresa = ObtenerEmpresa();
            Tipo? tipo = ObtenerTipo();
            if (empresa == null || tipo == null)
                return;

            if (!TryLeerFecha(FechaInicioTB, HoraInicioTB, out DateTime inicio)
                || !TryLeerFecha(FechaFinTB, HoraFinTB, out DateTime fin))
            {
                MessageBox.Show("Fecha incorrecta. Use el formato dd/mm/aaaa y hh:mm:ss.");
                return;
            }

            if (fin < inicio)
            {
                MessageBox.Show("La fecha de fin no puede ser anterior a la de inicio.");
                return;
            }

            Gestion modificada = _gestion.CopiarParaEditar();
            modificada.Empresa = empresa;
            modificada.Tipo = tipo;
            modificada.Cobrar = CobrarCB.IsChecked == true;
            modificada.Comentario = comentarioTB.Text.Trim();
            modificada.CambiarFechas(inicio, fin);

            if (EjecutarEnArchivo("guardar", modificada.GuardarCambios))
                Global.mainWindow.VolverAGestiones();
        }

        private static bool TryLeerFecha(TextBox fecha, TextBox hora, out DateTime resultado) =>
            DateTime.TryParseExact(
                fecha.Text.Trim() + " " + hora.Text.Trim(),
                new[] { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out resultado);

        private void EliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxSiNo msgbox = new MessageBoxSiNo("¿Está seguro de que desea eliminar esta gestión?");
            msgbox.SetOwner(Global.mainWindow);

            if (msgbox.CustomShowDialog() == MessageBoxResult.Yes
                && EjecutarEnArchivo("eliminar", _gestion.Eliminar))
            {
                Global.mainWindow.VolverAGestiones();
            }
        }

        /// <summary>
        /// Si falla (por ejemplo, porque el archivo está abierto en Excel) avisa y deja al usuario
        /// en esta pantalla para que no pierda lo que ha escrito.
        /// </summary>
        private static bool EjecutarEnArchivo(string accion, Action<string> operacion)
        {
            try
            {
                operacion(Global.GlobalConfiguration.ruta_archivo_resultados);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"No se pudo {accion} la gestión.");
                MessageBox.Show($"No se ha podido {accion} la gestión.\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void VolverBtn_Click(object sender, RoutedEventArgs e) => Global.mainWindow.VolverAGestiones();

        private void CancelarBtn_Click(object sender, RoutedEventArgs e) => Global.mainWindow.VolverAGestiones();
    }
}
