using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ContadorAsesoria.Views.Datos
{
    /// <summary>
    /// Alta, edición y borrado de empresas y tipos dentro de la ventana principal.
    /// Sustituye a las antiguas ventanas emergentes de "Opciones".
    /// </summary>
    public partial class DatosView : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private static readonly SolidColorBrush SelectionBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xF1, 0xFC));
        private static readonly SolidColorBrush AccentBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x6E, 0xBE));
        private static readonly SolidColorBrush PillBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF2, 0xF7));
        private static readonly SolidColorBrush HoverBrush = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xFB));
        private static readonly SolidColorBrush MutedBrush = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80));

        private Border? _empresaSeleccionada;
        private Empresa? _empresaEditando;
        private Border? _tipoSeleccionado;
        private Tipo? _tipoEditando;

        public DatosView()
        {
            InitializeComponent();

            IsVisibleChanged += DatosView_IsVisibleChanged;

            RecargarEmpresas();
            RecargarTipos();
        }

        private void DatosView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true)
            {
                RecargarEmpresas();
                RecargarTipos();
            }
        }

        private static string RutaEmpresas => Global.GlobalConfiguration.ruta_archivo_empresas;
        private static string RutaTipos => Global.GlobalConfiguration.ruta_archivo_tipos;

        // ============================================================
        //  EMPRESAS
        // ============================================================

        private void RecargarEmpresas()
        {
            try
            {
                _empresaSeleccionada = null;
                _empresaEditando = null;
                LimpiarFormularioEmpresa();

                string filtro = (empresaBuscarTB.Text ?? string.Empty).Trim();

                var empresas = DataStore.Instance.Empresas
                    .Where(e => string.IsNullOrEmpty(filtro)
                             || (e.Abreviatura + " " + e.Nombre).IndexOf(filtro, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                EmpresasStackPanel.Children.Clear();
                foreach (var empresa in empresas)
                {
                    EmpresasStackPanel.Children.Add(
                        CrearItem(empresa.Abreviatura, empresa.Nombre, empresa.NIF, empresa, EmpresaItem_MouseDown));
                }

                empresaBuscarClearBtn.Visibility = string.IsNullOrEmpty(filtro) ? Visibility.Collapsed : Visibility.Visible;
                ActualizarBotonesEmpresa();
            }
            catch (Exception ex)
            {
                Logger.Error("RecargarEmpresas: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        private void LimpiarFormularioEmpresa()
        {
            empresaAbrevTB.Text = string.Empty;
            empresaNombreTB.Text = string.Empty;
            empresaNifTB.Text = string.Empty;
        }

        private void CargarFormularioEmpresa(Empresa empresa)
        {
            empresaAbrevTB.Text = empresa.Abreviatura;
            empresaNombreTB.Text = empresa.Nombre;
            empresaNifTB.Text = empresa.NIF;
        }

        /// <summary>
        /// "Añadir" solo se activa al dar de alta una empresa nueva con todos los campos rellenos.
        /// "Guardar" solo se activa cuando hay una empresa seleccionada y se ha modificado algún campo.
        /// "Eliminar" solo está disponible cuando hay una empresa seleccionada.
        /// </summary>
        private void ActualizarBotonesEmpresa()
        {
            bool esNuevo = _empresaEditando == null;

            if (esNuevo)
            {
                bool listoParaAnadir =
                    !string.IsNullOrWhiteSpace(empresaAbrevTB.Text) &&
                    !string.IsNullOrWhiteSpace(empresaNombreTB.Text) &&
                    !string.IsNullOrWhiteSpace(empresaNifTB.Text);

                empresaAnadirBtn.IsEnabled = listoParaAnadir;
                empresaGuardarBtn.IsEnabled = false;
                empresaEliminarBtn.IsEnabled = false;
                return;
            }

            bool hayCambios =
                !string.Equals(empresaAbrevTB.Text.Trim().ToUpper(), _empresaEditando!.Abreviatura, StringComparison.Ordinal) ||
                !string.Equals(empresaNombreTB.Text.Trim(), _empresaEditando!.Nombre, StringComparison.Ordinal) ||
                !string.Equals(empresaNifTB.Text.Trim(), _empresaEditando!.NIF, StringComparison.Ordinal);

            empresaAnadirBtn.IsEnabled = false;
            empresaGuardarBtn.IsEnabled = hayCambios;
            empresaEliminarBtn.IsEnabled = true;
        }

        private void EmpresaItem_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Border item || item.Tag is not Empresa empresa)
                return;

            // Clic sobre la empresa ya seleccionada: se deselecciona.
            if (_empresaSeleccionada == item)
            {
                MarcarItem(item, false);
                _empresaSeleccionada = null;
                _empresaEditando = null;
                LimpiarFormularioEmpresa();
                ActualizarBotonesEmpresa();
                return;
            }

            if (_empresaSeleccionada != null)
                MarcarItem(_empresaSeleccionada, false);

            MarcarItem(item, true);
            _empresaSeleccionada = item;
            _empresaEditando = empresa;

            CargarFormularioEmpresa(empresa);
            ActualizarBotonesEmpresa();
        }

        private void EmpresaCampo_TextChanged(object sender, TextChangedEventArgs e) => ActualizarBotonesEmpresa();

        private void EmpresaBuscarTB_TextChanged(object sender, TextChangedEventArgs e) => RecargarEmpresas();

        private void EmpresaBuscarClearBtn_Click(object sender, RoutedEventArgs e)
        {
            empresaBuscarTB.Clear();
            empresaBuscarTB.Focus();
        }

        private void EmpresaAnadirBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_empresaEditando != null)
                return;

            GuardarEmpresa(nueva: true);
        }

        private void EmpresaGuardarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_empresaEditando == null)
                return;

            GuardarEmpresa(nueva: false);
        }

        private void GuardarEmpresa(bool nueva)
        {
            try
            {
                string abreviatura = empresaAbrevTB.Text.Trim();
                string nombre = empresaNombreTB.Text.Trim();
                string nif = empresaNifTB.Text.Trim();

                if (string.IsNullOrEmpty(abreviatura) || string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(nif))
                {
                    MessageBox.Show("Rellene la abreviatura, el nombre y el NIF.");
                    return;
                }

                var empresas = new List<Empresa>(DataStore.Instance.Empresas);

                foreach (var empresa in empresas)
                {
                    bool esLaEditada = !nueva && _empresaEditando != null &&
                        string.Equals(empresa.Abreviatura, _empresaEditando.Abreviatura, StringComparison.OrdinalIgnoreCase);
                    if (esLaEditada)
                        continue;

                    if (string.Equals(empresa.Abreviatura, abreviatura, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("La abreviatura está repetida.");
                        return;
                    }
                    if (string.Equals(empresa.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("El nombre está repetido.");
                        return;
                    }
                    if (string.Equals(empresa.NIF, nif, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("El NIF está repetido.");
                        return;
                    }
                }

                if (nueva)
                {
                    empresas.Add(new Empresa { Abreviatura = abreviatura.ToUpper(), Nombre = nombre, NIF = nif });
                }
                else
                {
                    foreach (var empresa in empresas)
                    {
                        if (string.Equals(empresa.Abreviatura, _empresaEditando!.Abreviatura, StringComparison.OrdinalIgnoreCase))
                        {
                            empresa.Abreviatura = abreviatura.ToUpper();
                            empresa.Nombre = nombre;
                            empresa.NIF = nif;
                            break;
                        }
                    }
                }

                Empresa.GuardarEnArchivo(empresas.OrderBy(x => x.Nombre).ToList(), RutaEmpresas);
                RefrescarDatos();
            }
            catch (Exception ex)
            {
                Logger.Error("GuardarEmpresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar la empresa.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EmpresaEliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_empresaEditando == null)
                {
                    MessageBox.Show("Seleccione la empresa que desea eliminar.");
                    return;
                }

                var mensaje = new MessageBoxSiNo($"¿Está seguro de que desea eliminar la empresa «{_empresaEditando.Abreviatura} - {_empresaEditando.Nombre}»?");
                mensaje.SetOwner(Global.mainWindow);
                if (mensaje.CustomShowDialog() != MessageBoxResult.Yes)
                    return;

                var empresas = new List<Empresa>(DataStore.Instance.Empresas);
                empresas.RemoveAll(x => string.Equals(x.Abreviatura, _empresaEditando.Abreviatura, StringComparison.OrdinalIgnoreCase));

                Empresa.GuardarEnArchivo(empresas, RutaEmpresas);
                RefrescarDatos();
            }
            catch (Exception ex)
            {
                Logger.Error("EmpresaEliminarBtn_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al eliminar la empresa.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============================================================
        //  TIPOS
        // ============================================================

        private void RecargarTipos()
        {
            try
            {
                _tipoSeleccionado = null;
                _tipoEditando = null;
                LimpiarFormularioTipo();

                string filtro = (tipoBuscarTB.Text ?? string.Empty).Trim();

                var tipos = DataStore.Instance.Tipos
                    .Where(t => string.IsNullOrEmpty(filtro)
                             || (t.Abreviatura + " " + t.Nombre).IndexOf(filtro, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                TiposStackPanel.Children.Clear();
                foreach (var tipo in tipos)
                {
                    TiposStackPanel.Children.Add(
                        CrearItem(tipo.Abreviatura, tipo.Nombre, null, tipo, TipoItem_MouseDown));
                }

                tipoBuscarClearBtn.Visibility = string.IsNullOrEmpty(filtro) ? Visibility.Collapsed : Visibility.Visible;
                ActualizarBotonesTipo();
            }
            catch (Exception ex)
            {
                Logger.Error("RecargarTipos: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        private void LimpiarFormularioTipo()
        {
            tipoAbrevTB.Text = string.Empty;
            tipoNombreTB.Text = string.Empty;
        }

        private void CargarFormularioTipo(Tipo tipo)
        {
            tipoAbrevTB.Text = tipo.Abreviatura;
            tipoNombreTB.Text = tipo.Nombre;
        }

        /// <summary>
        /// "Añadir" solo se activa al dar de alta un tipo nuevo con todos los campos rellenos.
        /// "Guardar" solo se activa cuando hay un tipo seleccionado y se ha modificado algún campo.
        /// "Eliminar" solo está disponible cuando hay un tipo seleccionado.
        /// </summary>
        private void ActualizarBotonesTipo()
        {
            bool esNuevo = _tipoEditando == null;

            if (esNuevo)
            {
                bool listoParaAnadir =
                    !string.IsNullOrWhiteSpace(tipoAbrevTB.Text) &&
                    !string.IsNullOrWhiteSpace(tipoNombreTB.Text);

                tipoAnadirBtn.IsEnabled = listoParaAnadir;
                tipoGuardarBtn.IsEnabled = false;
                tipoEliminarBtn.IsEnabled = false;
                return;
            }

            bool hayCambios =
                !string.Equals(tipoAbrevTB.Text.Trim().ToUpper(), _tipoEditando!.Abreviatura, StringComparison.Ordinal) ||
                !string.Equals(tipoNombreTB.Text.Trim(), _tipoEditando!.Nombre, StringComparison.Ordinal);

            tipoAnadirBtn.IsEnabled = false;
            tipoGuardarBtn.IsEnabled = hayCambios;
            tipoEliminarBtn.IsEnabled = true;
        }

        private void TipoItem_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Border item || item.Tag is not Tipo tipo)
                return;

            // Clic sobre el tipo ya seleccionado: se deselecciona.
            if (_tipoSeleccionado == item)
            {
                MarcarItem(item, false);
                _tipoSeleccionado = null;
                _tipoEditando = null;
                LimpiarFormularioTipo();
                ActualizarBotonesTipo();
                return;
            }

            if (_tipoSeleccionado != null)
                MarcarItem(_tipoSeleccionado, false);

            MarcarItem(item, true);
            _tipoSeleccionado = item;
            _tipoEditando = tipo;

            CargarFormularioTipo(tipo);
            ActualizarBotonesTipo();
        }

        private void TipoCampo_TextChanged(object sender, TextChangedEventArgs e) => ActualizarBotonesTipo();

        private void TipoBuscarTB_TextChanged(object sender, TextChangedEventArgs e) => RecargarTipos();

        private void TipoBuscarClearBtn_Click(object sender, RoutedEventArgs e)
        {
            tipoBuscarTB.Clear();
            tipoBuscarTB.Focus();
        }

        private void TipoAnadirBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_tipoEditando != null)
                return;

            GuardarTipo(nueva: true);
        }

        private void TipoGuardarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_tipoEditando == null)
                return;

            GuardarTipo(nueva: false);
        }

        private void GuardarTipo(bool nueva)
        {
            try
            {
                string abreviatura = tipoAbrevTB.Text.Trim();
                string nombre = tipoNombreTB.Text.Trim();

                if (string.IsNullOrEmpty(abreviatura) || string.IsNullOrEmpty(nombre))
                {
                    MessageBox.Show("Rellene la abreviatura y el nombre.");
                    return;
                }

                var tipos = new List<Tipo>(DataStore.Instance.Tipos);

                foreach (var tipo in tipos)
                {
                    bool esElEditado = !nueva && _tipoEditando != null &&
                        string.Equals(tipo.Abreviatura, _tipoEditando.Abreviatura, StringComparison.OrdinalIgnoreCase);
                    if (esElEditado)
                        continue;

                    if (string.Equals(tipo.Abreviatura, abreviatura, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("La abreviatura está repetida.");
                        return;
                    }
                    if (string.Equals(tipo.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("El nombre está repetido.");
                        return;
                    }
                }

                if (nueva)
                {
                    tipos.Add(new Tipo { Abreviatura = abreviatura.ToUpper(), Nombre = nombre });
                }
                else
                {
                    foreach (var tipo in tipos)
                    {
                        if (string.Equals(tipo.Abreviatura, _tipoEditando!.Abreviatura, StringComparison.OrdinalIgnoreCase))
                        {
                            tipo.Abreviatura = abreviatura.ToUpper();
                            tipo.Nombre = nombre;
                            break;
                        }
                    }
                }

                Tipo.GuardarEnArchivo(tipos, RutaTipos);
                RefrescarDatos();
            }
            catch (Exception ex)
            {
                Logger.Error("GuardarTipo: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar el tipo.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TipoEliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_tipoEditando == null)
                {
                    MessageBox.Show("Seleccione el tipo que desea eliminar.");
                    return;
                }

                var mensaje = new MessageBoxSiNo($"¿Está seguro de que desea eliminar el tipo «{_tipoEditando.Abreviatura} - {_tipoEditando.Nombre}»?");
                mensaje.SetOwner(Global.mainWindow);
                if (mensaje.CustomShowDialog() != MessageBoxResult.Yes)
                    return;

                var tipos = new List<Tipo>(DataStore.Instance.Tipos);
                tipos.RemoveAll(x => string.Equals(x.Abreviatura, _tipoEditando.Abreviatura, StringComparison.OrdinalIgnoreCase));

                Tipo.GuardarEnArchivo(tipos, RutaTipos);
                RefrescarDatos();
            }
            catch (Exception ex)
            {
                Logger.Error("TipoEliminarBtn_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al eliminar el tipo.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============================================================
        //  COMÚN
        // ============================================================

        private void RefrescarDatos()
        {
            DataStore.Instance.Refresh(force: true);
            MainView.UpdateUIEvent?.Invoke();

            RecargarEmpresas();
            RecargarTipos();
        }

        private static Border CrearItem(string abreviatura, string nombre, string? meta, object? tag, MouseButtonEventHandler onMouseDown)
        {
            var grid = new Grid { Background = Brushes.Transparent };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var abreviaturaText = new TextBlock
            {
                Text = abreviatura,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.Black,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var pill = new Border
            {
                Child = abreviaturaText,
                Background = PillBrush,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 3, 7, 3),
                Margin = new Thickness(0, 0, 10, 0),
                MinWidth = 46,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(pill, 0);

            var nombreText = new TextBlock
            {
                Text = nombre,
                FontSize = 14,
                Foreground = Brushes.Black,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(nombreText, 1);

            grid.Children.Add(pill);
            grid.Children.Add(nombreText);

            if (!string.IsNullOrEmpty(meta))
            {
                var metaText = new TextBlock
                {
                    Text = meta,
                    FontSize = 12.5,
                    Foreground = MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0)
                };
                Grid.SetColumn(metaText, 2);
                grid.Children.Add(metaText);
            }

            var item = new Border
            {
                Child = grid,
                Tag = tag,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(3, 0, 0, 0),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6),
                Margin = new Thickness(0, 2, 0, 2),
                Cursor = Cursors.Hand
            };
            item.MouseDown += onMouseDown;
            item.MouseEnter += Item_MouseEnter;
            item.MouseLeave += Item_MouseLeave;

            return item;
        }

        private static void MarcarItem(Border item, bool seleccionado)
        {
            if (seleccionado)
            {
                item.Background = SelectionBrush;
                item.BorderBrush = AccentBrush;
            }
            else
            {
                item.Background = Brushes.Transparent;
                item.BorderBrush = Brushes.Transparent;
            }

            if (item.Child is Grid grid && grid.Children.Count > 0
                && grid.Children[0] is Border pill && pill.Child is TextBlock abreviatura)
            {
                if (seleccionado)
                {
                    pill.Background = Brushes.White;
                    abreviatura.Foreground = AccentBrush;
                }
                else
                {
                    pill.Background = PillBrush;
                    abreviatura.Foreground = Brushes.Black;
                }
            }
        }

        private static void Item_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Border item && !ReferenceEquals(item.BorderBrush, AccentBrush))
                item.Background = HoverBrush;
        }

        private static void Item_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Border item && !ReferenceEquals(item.BorderBrush, AccentBrush))
                item.Background = Brushes.Transparent;
        }
    }
}
