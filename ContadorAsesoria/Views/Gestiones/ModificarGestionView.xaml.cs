using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>
    /// Modifica una gestión guardada o añade una a mano.
    /// </summary>
    public partial class ModificarGestionView : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>La gestión tal y como está guardada, o una vacía si se está añadiendo.</summary>
        private readonly Gestion _gestion;
        private readonly bool _nueva;

        /// <summary>Al añadir, la fecha de fin acompaña a la de inicio mientras sean la misma.</summary>
        private DateTime? _fechaInicioAnterior;

        /// <summary>Evita reaccionar a eventos mientras se crean los controles.</summary>
        private readonly bool _listo;

        public ModificarGestionView(Gestion? gestion)
        {
            _nueva = gestion == null;
            _gestion = gestion ?? new Gestion { Usuario = Global.GlobalConfiguration.usuario };

            InitializeComponent();
            _listo = true;

            // Al asignar el texto se filtran las listas (TextChanged).
            empresaTB.Text = _gestion.Empresa.Nombre;
            tipoTB.Text = _gestion.Tipo.Nombre;
            FiltrarEmpresas();
            FiltrarTipos();

            CobrarCB.IsChecked = _gestion.Cobrar;
            comentarioTB.Text = _gestion.Comentario;

            if (_nueva)
            {
                TituloText.Text = "Añadir gestión";
                EliminarBtn.Visibility = Visibility.Collapsed;
                InicioFH.Fecha = FinFH.Fecha = _fechaInicioAnterior = DateTime.Today;
            }
            else
            {
                InicioFH.Valor = _gestion.FechaInicio;
                FinFH.Valor = _gestion.FechaFin;
                foreach (var pausa in _gestion.Pausas)
                    AñadirFilaPausa(pausa.FechaInicio, pausa.FechaFin);
            }

            InicioFH.Cambiado += InicioFH_Cambiado;
            FinFH.Cambiado += (_, _) => ActualizarTiempos();
            ActualizarTiempos();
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
        //  Fechas y pausas
        // ------------------------------------------------------------

        private void InicioFH_Cambiado(object? sender, EventArgs e)
        {
            if (_nueva && InicioFH.Fecha != _fechaInicioAnterior)
            {
                if (FinFH.Fecha == _fechaInicioAnterior)
                    FinFH.Fecha = InicioFH.Fecha;
                _fechaInicioAnterior = InicioFH.Fecha;
            }

            ActualizarTiempos();
        }

        private FilaPausa AñadirFilaPausa(DateTime? inicio, DateTime? fin)
        {
            var fila = new FilaPausa();
            fila.InicioFH.Valor = inicio;
            fila.FinFH.Valor = fin;
            fila.Cambiado += (_, _) => ActualizarTiempos();
            fila.Quitar += (_, _) =>
            {
                PausasPanel.Children.Remove(fila);
                ActualizarTiempos();
            };
            PausasPanel.Children.Add(fila);
            return fila;
        }

        private void AñadirPausa_Click(object sender, RoutedEventArgs e)
        {
            var fila = AñadirFilaPausa(null, null);
            fila.InicioFH.Fecha = fila.FinFH.Fecha = InicioFH.Fecha;
            ActualizarTiempos();

            PausasScrollViewer.UpdateLayout();
            PausasScrollViewer.ScrollToEnd();
            fila.InicioFH.EscribirHora();
        }

        /// <summary>Lee las fechas y las pausas. Si no se pueden guardar, explica por qué.</summary>
        private string? LeerTiempos(out DateTime inicio, out DateTime fin, out List<Pausa> pausas)
        {
            const string formato = "La hora se escribe hh:mm o hh:mm:ss.";
            inicio = InicioFH.Valor ?? default;
            fin = FinFH.Valor ?? default;
            pausas = new List<Pausa>();

            if (InicioFH.Valor == null)
                return "Falta la fecha o la hora de inicio, o no es correcta. " + formato;
            if (FinFH.Valor == null)
                return "Falta la fecha o la hora de fin, o no es correcta. " + formato;

            foreach (FilaPausa fila in PausasPanel.Children)
            {
                if (fila.InicioFH.Valor is not DateTime inicioPausa || fila.FinFH.Valor is not DateTime finPausa)
                    return $"La pausa {PausasPanel.Children.IndexOf(fila) + 1} no está completa o tiene una hora incorrecta. {formato}";
                pausas.Add(new Pausa { FechaInicio = inicioPausa, FechaFin = finPausa });
            }

            // Una gestión antigua con tiempos incoherentes se puede modificar si no se tocan.
            if (_gestion.TieneEstosTiempos(inicio, fin, pausas))
                return null;

            pausas = pausas.OrderBy(p => p.FechaInicio).ToList();
            return Gestion.ErrorDeTiempos(inicio, fin, pausas);
        }

        private void ActualizarTiempos()
        {
            SinPausasText.Visibility = PausasPanel.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (LeerTiempos(out DateTime inicio, out DateTime fin, out var pausas) != null)
            {
                TiempoText.Text = "–";
                return;
            }

            Gestion prueba = _gestion.CopiarParaEditar();
            prueba.CambiarTiempos(inicio, fin, pausas);
            TiempoText.Text = prueba.TiempoTotal;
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

            if (LeerTiempos(out DateTime inicio, out DateTime fin, out var pausas) is string error)
            {
                MessageBox.Show(error, "No se puede guardar", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Gestion modificada = _gestion.CopiarParaEditar();
            modificada.Empresa = empresa;
            modificada.Tipo = tipo;
            modificada.Cobrar = CobrarCB.IsChecked == true;
            modificada.Comentario = comentarioTB.Text.Trim();
            modificada.CambiarTiempos(inicio, fin, pausas);

            if (EjecutarEnArchivo("guardar", _nueva ? modificada.Agregar : modificada.GuardarCambios))
                Global.mainWindow.VolverAGestiones();
        }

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
