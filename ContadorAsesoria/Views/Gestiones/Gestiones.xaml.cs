using ContadorAsesoria.Windows;
using ContadorAsesoria.Windows.Utils;
using ContadorAsesoria.Model;
using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>
    /// Interaction logic for Gestiones.xaml
    /// </summary>
    public partial class Gestiones : UserControl
    {
        /// <summary>Todo lo que hay en el archivo.</summary>
        private List<Gestion> todas = new List<Gestion>();

        /// <summary>Lo que se muestra: <see cref="todas"/> con los filtros y el orden aplicados.</summary>
        List<Gestion> gestiones = new List<Gestion>();

        private const int PeriodoTodo = 0, PeriodoHoy = 1, PeriodoEstaSemana = 2, PeriodoEsteMes = 3,
            PeriodoMesPasado = 4, PeriodoEsteAño = 5, PeriodoOtrasFechas = 6;

        /// <summary>Los filtros se están cambiando desde el código: se aplican una sola vez al final.</summary>
        private bool cambiandoFiltros = true;

        /// <summary>Espera a que se deje de escribir para no rehacer la tabla con cada tecla.</summary>
        private readonly DispatcherTimer esperaEscritura = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        private int gestionesPorPagina = 100;
        private int paginaActual;
        private string? rutaCargada;
        private DateTime fechaModificacionCargadaUtc;
        private int columnaOrdenada = 3;
        private bool ordenAscendente;
        private bool primerClickPendiente = true;
        private bool inicializandoTamañoPagina;

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>Parte del ancho de la tabla de cada columna.</summary>
        private static readonly double[] AnchosColumnas = { 19.4, 9.7, 12.6, 10.7, 10.7, 9.7, 7.8, 19.4 };

        private const double AnchoMinimoTabla = 1080;

        /// <summary>La cabecera y cinco filas.</summary>
        private const double AltoMinimoTabla = 260;

        public Gestiones()
        {
            InitializeComponent();
            AñadirColumnas(cabeceraGrid);
            RellenarTipos();
            esperaEscritura.Tick += (_, _) => FiltrosCambiados();
            cambiandoFiltros = false;

            CargarTamañoPaginaConfigurado();
        }

        private void CargarTamañoPaginaConfigurado()
        {
            int tamañoConfigurado = Global.GlobalConfiguration.gestiones_por_pagina;
            if (tamañoConfigurado <= 0)
                tamañoConfigurado = 100;

            inicializandoTamañoPagina = true;
            gestionesPorPagina = tamañoConfigurado;

            ComboBoxItem? opcion = TamañoPaginaComboBox.Items
                .OfType<ComboBoxItem>()
                .FirstOrDefault(item =>
                    String.Equals(item.Tag?.ToString(), tamañoConfigurado.ToString(), StringComparison.Ordinal));

            if (opcion != null)
            {
                TamañoPaginaComboBox.SelectedItem = opcion;
                TamañoPaginaComboBox.Text = tamañoConfigurado.ToString();
            }
            else
            {
                TamañoPaginaComboBox.SelectedIndex = -1;
                TamañoPaginaComboBox.Text = tamañoConfigurado.ToString();
            }

            inicializandoTamañoPagina = false;
        }


        private IEnumerable<Gestion> GestionesDeLaPagina() =>
            gestiones.Skip(paginaActual * gestionesPorPagina).Take(gestionesPorPagina);

        private void LlenarStackPanel()
        {
            var estilo = (Style)Resources["FilaStyle"];
            foreach (var gestion in GestionesDeLaPagina())
            {
                var celdas = new Grid();
                AñadirColumnas(celdas);

                AñadirTexto(celdas, 0, gestion.Empresa.Nombre).FontWeight = FontWeights.Bold;
                AñadirTexto(celdas, 1, gestion.Empresa.NIF);
                AñadirTexto(celdas, 2, gestion.Tipo.Nombre);
                AñadirTexto(celdas, 3, Formato.DiaYHora(gestion.FechaInicio));
                AñadirTexto(celdas, 4, Formato.DiaYHora(gestion.FechaFin));
                AñadirTexto(celdas, 5, Formato.Tiempo(gestion.TiempoTotal));
                AñadirTexto(celdas, 6, gestion.Cobrar ? "Sí" : "No");
                AñadirTexto(celdas, 7, gestion.Comentario);

                var fila = new Button { Style = estilo, Content = celdas, Tag = gestion };
                fila.Click += Fila_Click;
                GestionesStackPanel.Children.Add(fila);
            }
        }

        private static void AñadirColumnas(Grid fila)
        {
            foreach (double ancho in AnchosColumnas)
                fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ancho, GridUnitType.Star) });
        }

        private static TextBlock AñadirTexto(Grid fila, int columna, string? texto)
        {
            var celda = new TextBlock
            {
                Text = texto,
                ToolTip = string.IsNullOrEmpty(texto) ? null : texto,
                // Tiempo total a la derecha y Cobrable centrado; el resto, a la izquierda.
                TextAlignment = columna switch { 5 => TextAlignment.Right, 6 => TextAlignment.Center, _ => TextAlignment.Left },
                Margin = columna switch { 5 => new Thickness(0, 0, 12, 0), 6 => new Thickness(0), _ => new Thickness(12, 0, 8, 0) },
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            celda.ToolTipOpening += Celda_ToolTipOpening;
            Grid.SetColumn(celda, columna);
            fila.Children.Add(celda);
            return celda;
        }

        /// <summary>El texto completo solo hace falta cuando no cabe.</summary>
        private static void Celda_ToolTipOpening(object sender, ToolTipEventArgs e)
        {
            var celda = (TextBlock)sender;
            var entera = new TextBlock { Text = celda.Text, FontFamily = celda.FontFamily, FontSize = celda.FontSize, FontWeight = celda.FontWeight };
            Typography.SetNumeralAlignment(entera, Typography.GetNumeralAlignment(celda));
            entera.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            e.Handled = entera.DesiredSize.Width <= celda.ActualWidth + 0.5;
        }

        private void Fila_Click(object sender, RoutedEventArgs e) =>
            Global.mainWindow.MostrarModificarGestion((Gestion)((Button)sender).Tag);

        private void Añadir_Click(object sender, RoutedEventArgs e) => Global.mainWindow.MostrarModificarGestion(null);

        private void Exportar_Click(object sender, RoutedEventArgs e)
        {
            // Si se acaba de escribir en el filtro, la tabla todavía no lo tiene en cuenta.
            if (esperaEscritura.IsEnabled)
                FiltrosCambiados();

            var nuevas = new List<Gestion>();
            if (gestiones.Count > 0
                && Mensaje.Intentar("No se ha podido leer qué gestiones están ya exportadas",
                    () => nuevas = Exportadas.SinExportar(Global.GlobalConfiguration.ruta_archivo_resultados, gestiones)))
            {
                Mensaje.MostrarConVelo(new ExportarGestiones(gestiones, nuevas, GestionesDeLaPagina().ToList(), LeerFiltro(), Global.mainWindow));
            }
        }

        private void OrdenarColumna_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Label header
                || !Int32.TryParse(header.Tag?.ToString(), out int columna)
                || columna is not (0 or 1 or 3 or 5))
            {
                return;
            }

            if (primerClickPendiente)
            {
                columnaOrdenada = columna;
                ordenAscendente = false;
                primerClickPendiente = false;
            }
            else if (columnaOrdenada == columna)
            {
                ordenAscendente = !ordenAscendente;
            }
            else
            {
                columnaOrdenada = columna;
                ordenAscendente = false;
            }

            AplicarOrden();
            paginaActual = 0;
            ActualizarPagina();
            ActualizarIndicadoresOrden();
        }

        // ------------------------------------------------------------
        //  Filtros
        // ------------------------------------------------------------

        private FiltroGestiones LeerFiltro() => new FiltroGestiones
        {
            Empresa = FiltroEmpresaTB.Text.Trim(),
            Tipo = FiltroTipoCB.SelectedIndex > 0 ? (string)FiltroTipoCB.SelectedItem : null,
            Desde = FiltroDesdeDP.SelectedDate?.Date,
            Hasta = FiltroHastaDP.SelectedDate?.Date,
            Cobrar = FiltroCobrarCB.SelectedIndex switch { 1 => true, 2 => false, _ => null }
        };

        private void AplicarFiltro()
        {
            FiltroGestiones filtro = LeerFiltro();
            LimpiarFiltrosBtn.IsEnabled = !filtro.EstaVacio;
            gestiones = todas.Where(filtro.Cumple).ToList();
            AplicarOrden();
        }

        private void FiltrosCambiados()
        {
            esperaEscritura.Stop();
            AplicarFiltro();
            paginaActual = 0;
            ActualizarPagina();
            FilasScrollViewer.ScrollToTop();
        }

        /// <summary>Tipos que aparecen en las gestiones, aunque ya no estén en Datos. Conserva el elegido.</summary>
        private void RellenarTipos()
        {
            string? elegido = FiltroTipoCB.SelectedIndex > 0 ? (string)FiltroTipoCB.SelectedItem : null;
            var tipos = new List<string> { "Todos" };
            tipos.AddRange(todas.Select(g => g.Tipo.Nombre).Where(t => !String.IsNullOrEmpty(t)).Distinct()
                .OrderBy(t => t, StringComparer.CurrentCultureIgnoreCase));

            bool anterior = cambiandoFiltros;
            cambiandoFiltros = true;
            FiltroTipoCB.ItemsSource = tipos;
            FiltroTipoCB.SelectedIndex = elegido == null ? 0 : Math.Max(0, tipos.IndexOf(elegido, 1));
            cambiandoFiltros = anterior;
        }

        private static (DateTime? Desde, DateTime? Hasta) FechasDe(int periodo)
        {
            // De lunes a domingo. DayOfWeek empieza en domingo.
            DateTime lunes = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            DateTime mes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            return periodo switch
            {
                PeriodoHoy => (DateTime.Today, DateTime.Today),
                PeriodoEstaSemana => (lunes, lunes.AddDays(6)),
                PeriodoEsteMes => (mes, mes.AddMonths(1).AddDays(-1)),
                PeriodoMesPasado => (mes.AddMonths(-1), mes.AddDays(-1)),
                PeriodoEsteAño => (new DateTime(mes.Year, 1, 1), new DateTime(mes.Year, 12, 31)),
                _ => (null, null)
            };
        }

        private void FiltroEmpresa_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (cambiandoFiltros)
                return;

            esperaEscritura.Stop();
            esperaEscritura.Start();
        }

        private void Filtro_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!cambiandoFiltros)
                FiltrosCambiados();
        }

        private void FiltroPeriodo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cambiandoFiltros || FiltroPeriodoCB.SelectedIndex == PeriodoOtrasFechas)
                return;

            cambiandoFiltros = true;
            (FiltroDesdeDP.SelectedDate, FiltroHastaDP.SelectedDate) = FechasDe(FiltroPeriodoCB.SelectedIndex);
            cambiandoFiltros = false;
            FiltrosCambiados();
        }

        private void FiltroFecha_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cambiandoFiltros)
                return;

            var fechas = (FiltroDesdeDP.SelectedDate, FiltroHastaDP.SelectedDate);
            cambiandoFiltros = true;
            FiltroPeriodoCB.SelectedIndex = Enumerable.Range(PeriodoTodo, PeriodoOtrasFechas)
                .Where(p => FechasDe(p) == fechas).DefaultIfEmpty(PeriodoOtrasFechas).First();
            cambiandoFiltros = false;
            FiltrosCambiados();
        }

        private void LimpiarFiltros_Click(object sender, RoutedEventArgs e)
        {
            cambiandoFiltros = true;
            FiltroEmpresaTB.Text = String.Empty;
            FiltroTipoCB.SelectedIndex = 0;
            FiltroPeriodoCB.SelectedIndex = PeriodoTodo;
            FiltroDesdeDP.SelectedDate = null;
            FiltroHastaDP.SelectedDate = null;
            FiltroCobrarCB.SelectedIndex = 0;
            cambiandoFiltros = false;
            FiltrosCambiados();
        }

        /// <summary>Ordena la lista según la columna y el sentido que indica la cabecera.</summary>
        private void AplicarOrden()
        {
            IEnumerable<Gestion> ordenadas = columnaOrdenada switch
            {
                0 => ordenAscendente
                    ? gestiones.OrderBy(g => g.Empresa?.Nombre)
                    : gestiones.OrderByDescending(g => g.Empresa?.Nombre),
                1 => ordenAscendente
                    ? gestiones.OrderBy(g => g.Empresa?.NIF)
                    : gestiones.OrderByDescending(g => g.Empresa?.NIF),
                3 => ordenAscendente
                    ? gestiones.OrderBy(g => g.FechaInicio)
                    : gestiones.OrderByDescending(g => g.FechaInicio),
                5 => ordenAscendente
                    ? gestiones.OrderBy(g => ParseTiempo(g.TiempoTotal))
                    : gestiones.OrderByDescending(g => ParseTiempo(g.TiempoTotal)),
                _ => gestiones
            };

            gestiones = ordenadas.ToList();
        }

        private static TimeSpan ParseTiempo(string? tiempo)
        {
            return Gestion.ParsearTiempo(tiempo) ?? TimeSpan.Zero;
        }

        private void ActualizarIndicadoresOrden()
        {
            if (cabeceraGrid == null)
            {
                return;
            }

            string[] nombres =
            {
                "Nombre empresa", "NIF", "Tipo", "Fecha inicio",
                "Fecha fin", "Tiempo total", "Cobrable", "Comentario"
            };

            foreach (var elemento in cabeceraGrid.Children)
            {
                if (elemento is not Label header
                    || !Int32.TryParse(header.Tag?.ToString(), out int columna))
                {
                    continue;
                }

                string indicador = columnaOrdenada == columna
                    ? (ordenAscendente ? " ▲" : " ▼")
                    : String.Empty;
                header.Content = nombres[columna] + indicador;
            }
        }

        // Salta cada vez que se muestra la vista; solo relee si el archivo ha cambiado.
        private async void GridGestionesLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await CargarGestionesAsync();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudieron cargar las gestiones.");
                if (Mensaje.Reintentar("No se han podido leer las gestiones", ex, "Cerrar"))
                    GridGestionesLoaded(sender, e);
            }
        }

        // La cabecera no tiene barra propia: copia el desplazamiento horizontal de las filas.
        private void FilasScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.HorizontalChange == 0 && e.ExtentWidthChange == 0 && e.ViewportWidthChange == 0)
                return;

            if (e.ViewportWidthChange != 0)
                AjustarAnchoTabla();

            CabeceraScrollViewer.ScrollToHorizontalOffset(FilasScrollViewer.HorizontalOffset);
        }

        /// <summary>
        /// Cabecera y filas tienen el mismo ancho, así sus columnas coinciden. La barra vertical queda en el
        /// margen de la página, para que la tabla llegue hasta donde llegan los filtros.
        /// </summary>
        private void AjustarAnchoTabla()
        {
            double barra = FilasScrollViewer.ActualWidth - FilasScrollViewer.ViewportWidth;
            gestionesGrid.Margin = new Thickness(0, 0, -barra, 0);
            CabeceraScrollViewer.Margin = new Thickness(0, 0, barra, 0);
            cabeceraGrid.Width = GestionesStackPanel.Width = Math.Max(AnchoMinimoTabla, FilasScrollViewer.ViewportWidth);
        }

        private void Pagina_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double visible = PaginaScrollViewer.ActualHeight - mainGrid.Margin.Top - mainGrid.Margin.Bottom;
            double minimo = ArribaPanel.DesiredSize.Height + FiltrosPanel.DesiredSize.Height
                + AltoMinimoTabla + Paginador.DesiredSize.Height;
            mainGrid.Height = Math.Max(visible, minimo);
        }

        private async Task CargarGestionesAsync()
        {
            string ruta = Global.GlobalConfiguration.ruta_archivo_resultados;
            DateTime fechaModificacion = File.Exists(ruta)
                ? File.GetLastWriteTimeUtc(ruta)
                : DateTime.MinValue;

            bool mismoArchivo = String.Equals(ruta, rutaCargada, StringComparison.OrdinalIgnoreCase);
            if (mismoArchivo
                && fechaModificacion == fechaModificacionCargadaUtc)
            {
                return;
            }

            List<string> ilegibles = new List<string>();
            todas = await Task.Run(() => Gestion.Leer(ruta, out ilegibles));
            rutaCargada = ruta;
            fechaModificacionCargadaUtc = fechaModificacion;

            // Tras modificar o eliminar se conservan los filtros, el orden y la página en la que estaba el usuario.
            RellenarTipos();
            AplicarFiltro();
            int ultimaPagina = Math.Max(0, (gestiones.Count - 1) / gestionesPorPagina);
            paginaActual = mismoArchivo ? Math.Min(paginaActual, ultimaPagina) : 0;
            ActualizarPagina();
            ActualizarIndicadoresOrden();

            AvisarDeIlegibles(ilegibles);
        }

        // ------------------------------------------------------------
        //  Líneas que no se pueden leer
        // ------------------------------------------------------------

        /// <summary>Siguen en el archivo; se avisa cada vez que se lee.</summary>
        private void AvisarDeIlegibles(List<string> ilegibles)
        {
            const int Maximo = 5;
            IlegiblesPanel.Visibility = ilegibles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            IlegiblesText.Text = ilegibles.Count == 1
                ? "Hay una línea del archivo de resultados que no se puede leer. No aparece aquí, pero sigue en el archivo."
                : $"Hay {ilegibles.Count} líneas del archivo de resultados que no se pueden leer. No aparecen aquí, pero siguen en el archivo.";
            IlegiblesLista.ItemsSource = ilegibles.Take(Maximo).Select(l => l.Trim().Length == 0 ? "(en blanco)" : l.Replace('\t', ' '))
                .Concat(ilegibles.Count > Maximo ? new[] { $"… y {ilegibles.Count - Maximo} más" } : Array.Empty<string>()).ToList();
            VerIlegibles(false);
        }

        private void VerIlegibles(bool ver)
        {
            IlegiblesLista.Visibility = ver ? Visibility.Visible : Visibility.Collapsed;
            VerIlegiblesBtn.Content = ver ? "Ocultar" : "Ver cuáles";
        }

        private void VerIlegiblesBtn_Click(object sender, RoutedEventArgs e) => VerIlegibles(IlegiblesLista.Visibility != Visibility.Visible);

        private void CerrarIlegiblesBtn_Click(object sender, RoutedEventArgs e) => IlegiblesPanel.Visibility = Visibility.Collapsed;

        private void ActualizarPagina()
        {
            GestionesStackPanel.Children.Clear();
            LlenarStackPanel();
            ExportarBtn.IsEnabled = gestiones.Count > 0;
            SinResultadosText.Visibility = gestiones.Count == 0 && todas.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            int totalPaginas = Math.Max(1,
                (int)Math.Ceiling(gestiones.Count / (double)gestionesPorPagina));
            PaginaTextBlock.Text = $"Página {paginaActual + 1} de {totalPaginas}";
        }

        private void PaginaAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (paginaActual <= 0)
                return;

            paginaActual--;
            ActualizarPagina();
        }

        private void PaginaSiguiente_Click(object sender, RoutedEventArgs e)
        {
            int totalPaginas = Math.Max(1,
                (int)Math.Ceiling(gestiones.Count / (double)gestionesPorPagina));
            if (paginaActual >= totalPaginas - 1)
                return;

            paginaActual++;
            ActualizarPagina();
        }

        private void TamañoPaginaComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (inicializandoTamañoPagina)
                return;

            if (TamañoPaginaComboBox.SelectedItem is ComboBoxItem item)
                AplicarTamañoPagina(item.Tag?.ToString(), guardar: true);
        }

        private void TamañoPaginaComboBox_LostFocus(object sender, RoutedEventArgs e)
        {
            AplicarTamañoPagina(TamañoPaginaComboBox.Text, guardar: true);
        }

        // PreviewKeyDown (tunneling) en lugar de KeyDown: se ejecuta ANTES de que el ComboBox
        // procese el Enter y cierre el desplegable, así el valor tecleado siempre se aplica.
        private void TamañoPaginaComboBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            AplicarTamañoPagina(TamañoPaginaComboBox.Text, guardar: true);
            TamañoPaginaComboBox.IsDropDownOpen = false;
            e.Handled = true;
            mainGrid.Focus();
        }

        // El ComboBox de paginación es editable y, al hacer clic sobre zonas no enfocables
        // (etiquetas, fondo de la tarjeta, filas...), el TextBox interior no pierde el foco,
        // por lo que no se ejecuta el LostFocus y no se aplica el valor tecleado.
        //
        // Notas importantes (comprobadas):
        //  - PreviewMouseLeftButtonDown es un evento "Direct": en el contenedor solo salta si
        //    el clic cae sobre el propio UserControl, NO sobre sus hijos. Por eso usamos
        //    PreviewMouseDown, que sí es "Tunnel" y llega siempre.
        //  - Keyboard.ClearFocus() NO lanza LostFocus (solo quita el foco de teclado), así que
        //    movemos el foco a un contenedor enfocable (mainGrid) para que sí se dispare.
        private void Gestiones_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            // Lo mismo con una fecha escrita a mano: se aplica al perder el foco.
            foreach (var fecha in new[] { FiltroDesdeDP, FiltroHastaDP })
            {
                if (fecha.IsKeyboardFocusWithin && !fecha.IsDropDownOpen && !IsInside(fecha, e.OriginalSource as DependencyObject))
                    mainGrid.Focus();
            }

            if (TamañoPaginaComboBox == null
                || !TamañoPaginaComboBox.IsKeyboardFocusWithin
                || TamañoPaginaComboBox.IsDropDownOpen)
            {
                return;
            }

            if (IsInside(TamañoPaginaComboBox, e.OriginalSource as DependencyObject))
                return;

            // Al mover el foco se dispara TamañoPaginaComboBox_LostFocus, que aplica el valor.
            mainGrid.Focus();
        }

        private static bool IsInside(DependencyObject ancestor, DependencyObject? node)
        {
            DependencyObject? actual = node;
            while (actual != null)
            {
                if (ReferenceEquals(actual, ancestor))
                    return true;

                actual = actual is Visual
                    ? VisualTreeHelper.GetParent(actual)
                    : LogicalTreeHelper.GetParent(actual);
            }

            return false;
        }

        private void AplicarTamañoPagina(string? valor, bool guardar = false)
        {
            if (!Int32.TryParse(valor, out int tamaño) || tamaño <= 0)
            {
                // Entrada no válida: devolvemos al cuadro el valor que está en vigor.
                TamañoPaginaComboBox.Text = gestionesPorPagina.ToString();
                return;
            }

            bool cambio = tamaño != gestionesPorPagina;

            gestionesPorPagina = tamaño;
            paginaActual = 0;

            string texto = tamaño.ToString();
            if (!String.Equals(TamañoPaginaComboBox.Text, texto, StringComparison.Ordinal))
                TamañoPaginaComboBox.Text = texto;

            if (guardar)
            {
                Global.GlobalConfiguration.gestiones_por_pagina = tamaño;
                GuardarConfiguracion();
            }

            // Solo reconstruimos si realmente cambió (evita reiniciar a la página 1 al abrir el desplegable).
            if (cambio && GestionesStackPanel != null)
                ActualizarPagina();
        }

        private void GuardarConfiguracion()
        {
            try
            {
                Global.GlobalConfiguration.Guardar();
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se pudo guardar el tamaño de paginación en appsettings.json.");
            }
        }
    }
}
