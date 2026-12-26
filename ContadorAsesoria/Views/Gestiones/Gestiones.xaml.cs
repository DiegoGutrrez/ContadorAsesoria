using ContadorAsesoria.Model;
using ContadorAsesoria.Windows;
using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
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

        public class Empresa1
        {
            public string Nombre { get; set; }
            public string NIF { get; set; }
            public string Tipo { get; set; }
            public decimal Cobrar { get; set; }
            public DateTime FechaInicio { get; set; }
            public DateTime FechaFin { get; set; }
            public int TiempoTotal { get; set; }
            public string Comentario { get; set; }
        }

        public List<Empresa1> Empresas = new List<Empresa1>();


        public Gestiones()
        {
            InitializeComponent();
            RellenarTipos();
            esperaEscritura.Tick += (_, _) => FiltrosCambiados();
            cambiandoFiltros = false;

            CargarTamañoPaginaConfigurado();
/*            Empresas = new List<Empresa1>
        {
            new Empresa1
            {
                Nombre = "Empresa1",
                NIF = "123456789",
                Tipo = "Tipo1",
                Cobrar = 1000.50m,
                FechaInicio = DateTime.Now.AddDays(-7),
                FechaFin = DateTime.Now,
                TiempoTotal = 30,
                Comentario = "Comentario 1"
            },
            new Empresa1
            {
                Nombre = "Empresa2",
                NIF = "987654321",
                Tipo = "Tipo2",
                Cobrar = 800.75m,
                FechaInicio = DateTime.Now.AddDays(-15),
                FechaFin = DateTime.Now.AddDays(-5),
                TiempoTotal = 20,
                Comentario = "Comentario 2"
            }

            
        };
            dataGrid.ItemsSource = Empresas;
*/
            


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


        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }


        public void LlenarStackPanel(List<Gestion> gestiones)
        {
            //GestionesStackPanel.Children.Clear();

            //for(int num = gestiones.Count - 1; num >= 0 ; num--)
            foreach (var gestion in gestiones
                .Skip(paginaActual * gestionesPorPagina)
                .Take(gestionesPorPagina))
            {
                //Gestion gestion = gestiones[num];
                Grid grid = new Grid();
                //grid.Margin = new Thickness(0, 2, 0, 2);
                grid.Background = Brushes.Transparent;
                grid.Height = 40;
                //grid.MouseDown += Empresa_MouseDown;

                RenderOptions.SetEdgeMode(grid, EdgeMode.Aliased);

                ColumnDefinition columna;
                for (int i = 0; i < 8; i++)
                {
                    columna = new ColumnDefinition();
                    if(i == 0)
                    {
                        //columna.MinWidth = 250;
                        columna.Width = new GridLength(300, GridUnitType.Pixel);
                    }
                        
                    if (i == 1)
                    {
                        //columna.MinWidth = 100;
                        columna.Width = new GridLength(100, GridUnitType.Pixel);
                    }
                        
                    if (i == 2)
                    {
                        //columna.MinWidth = 150;
                        columna.Width = new GridLength(150, GridUnitType.Pixel);
                    }
                        
                    if (i == 3)
                    {
                        columna.Width = new GridLength(125, GridUnitType.Pixel);
                    }
                        
                    if (i == 4)
                    {
                        columna.Width = new GridLength(125, GridUnitType.Pixel);
                    }
                        
                    if (i == 5)
                    {
                        columna.Width = new GridLength(100, GridUnitType.Pixel);
                    }

                    if (i == 6)
                    {
                        columna.Width = new GridLength(100, GridUnitType.Pixel);
                    }
                        
                    if (i == 7)
                    {
                        columna.MinWidth = 120;
                    }
                        

                    //columna.Width = new GridLength(0,GridUnitType.Auto);

                    grid.ColumnDefinitions.Add(columna);
                }

                

                TextBlock textBlock;

                for (int j = 0; j < 8; j++)
                {
                    if (j == 6)
                    {
                        if (gestion.Cobrar)
                        {
                            Border pill = new Border();
                            pill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EAF6EC"));
                            pill.CornerRadius = new CornerRadius(10);
                            pill.Padding = new Thickness(10, 2, 10, 2);
                            pill.HorizontalAlignment = HorizontalAlignment.Center;
                            pill.VerticalAlignment = VerticalAlignment.Center;
                            TextBlock pillText = new TextBlock();
                            pillText.Text = "Cobrar";
                            pillText.FontSize = 12;
                            pillText.FontWeight = FontWeights.SemiBold;
                            pillText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#177245"));
                            pill.Child = pillText;
                            Grid.SetColumn(pill, j);
                            grid.Children.Add(pill);
                        }
                        continue;
                    }

                    textBlock = new TextBlock();

                    if (j == 0)
                        textBlock.Text = gestion.Empresa.Nombre;
                    if (j == 1)
                        textBlock.Text = gestion.Empresa.NIF;
                    if (j == 2)
                        textBlock.Text = gestion.Tipo.Nombre;
                    if (j == 3)
                        textBlock.Text = gestion.FechaInicio.ToString("dd MMM · HH:mm", new CultureInfo("es-ES")).Replace(".", "");
                    if (j == 4)
                        textBlock.Text = gestion.FechaFin.ToString("dd MMM · HH:mm", new CultureInfo("es-ES")).Replace(".", "");
                    if (j == 5)
                        textBlock.Text = gestion.TiempoTotal;
                    if (j == 7)
                        textBlock.Text = gestion.Comentario;

                    textBlock.FontSize = 14;
                    // 14 = 10 (Padding del ScrollViewer de filas) + 4, igual que la cabecera.
                    if (j == 0 || j == 7)
                        textBlock.Margin = new Thickness(14,0,0,0); // Establecer el margen arriba y abajo
                    else
                        textBlock.Margin = new Thickness(0); // Establecer el margen arriba y abajo

                    textBlock.Padding = new Thickness(0);
                    textBlock.VerticalAlignment = VerticalAlignment.Center;
                    if (j != 0 && j != 7)
                        textBlock.HorizontalAlignment = HorizontalAlignment.Center;
                    textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
                    Grid.SetColumn(textBlock, j); // Establecer la posición del TextBlock en la segunda columna

                    /*Grid hola = new Grid();
                    hola.Background = Brushes.Black;
                    hola.Width = 1;
                    hola.HorizontalAlignment = HorizontalAlignment.Right;
                    Grid.SetColumn(hola, j);
                    grid.Children.Add(hola);*/

                    // Agregar los TextBlocks al Grid
                    grid.Children.Add(textBlock);


                    

                }

                Border border = new Border();
                border.Child = grid;
                border.Background = Brushes.Transparent;
                border.MouseEnter += Border_MouseEnter;
                border.MouseLeave += Border_MouseLeave;
                border.MouseDown += Border_MouseDown;

                // Cursor de mano (la fila se abre con doble clic)
                border.Cursor = Cursors.Hand;
                border.CornerRadius = new CornerRadius(8);
                // Sin padding horizontal: el margen de 14 del texto ya alinea con la cabecera
                // y así el ancho de la fila coincide con el de la cuadrícula de la cabecera.
                border.Padding = new Thickness(0);

                // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                GestionesStackPanel.Children.Add(border);

                /*GestionesStackPanel.UpdateLayout();

                Grid header = (Grid) GestionesStackPanel.Children[0];

                Label h = (Label)header.Children[0];

                for (int i = 0; i < 8; i++)
                {
                    grid.ColumnDefinitions[i].MinWidth = ((Grid)GestionesStackPanel.Children[0]).ColumnDefinitions[i].ActualWidth;
                    Debug.WriteLine(i + " - " + grid.ColumnDefinitions[i].MinWidth);
                }*/
            }
        }

        private void Border_MouseEnter(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;
            // Código que se ejecutará cuando el mouse entre en el Border
            border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1F5FB"));
        }

        private void Border_MouseLeave(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;
            // Código que se ejecutará cuando el mouse entre en el Border
            border.Background = Brushes.Transparent;
        }

        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
            {
                Border border = sender as Border;
                int i;
                for (i = 0; i < GestionesStackPanel.Children.Count; i++)
                {
                    if (GestionesStackPanel.Children[i].Equals(border))
                    {
                        break;
                    }
                }

                int indiceGlobal = paginaActual * gestionesPorPagina + i;
                Global.mainWindow.MostrarModificarGestion(gestiones[indiceGlobal]);
            }
        }

        /*private void GestionesGridSplitter_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
        {
            // Si se mueve el splitter hacia la izquierda o hacia la derecha
            if (e.HorizontalChange != 0)
            {
                // Muestra el mensaje con el cambio horizontal del splitter
                Debug.WriteLine("Se movió el splitter " + e.HorizontalChange + " unidades");
            }
        }*/

        private void GestionesGridSplitter_DragDelta(object sender, DragDeltaEventArgs e)
        {
            

            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[0].Width = new GridLength(grid.ColumnDefinitions[0].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
            }
        }

        private void GestionesGridSplitter2_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[1].Width = new GridLength(grid.ColumnDefinitions[1].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
            }
        }

        private void GestionesGridSplitter3_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[2].Width = new GridLength(grid.ColumnDefinitions[2].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
            }
        }

        private void GestionesGridSplitter4_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[3].Width = new GridLength(grid.ColumnDefinitions[3].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
            }
        }

        private void GestionesGridSplitter5_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[4].Width = new GridLength(grid.ColumnDefinitions[4].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
            }
        }

        private void GestionesGridSplitter6_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[5].Width = new GridLength(grid.ColumnDefinitions[5].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
            }
        }

        private void GestionesGridSplitter7_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var header = sender as Thumb;


            foreach (Grid grid in GestionesStackPanel.Children)
            {
                grid.ColumnDefinitions[6].Width = new GridLength(grid.ColumnDefinitions[6].ActualWidth + e.HorizontalChange, GridUnitType.Pixel);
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
                MessageBox.Show("Error al obtener las gestiones del archivo.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // La cabecera no tiene barra propia: replica el desplazamiento horizontal de las
        // filas. Ambos ScrollViewer comparten ancho de contenido y de viewport (ver el
        // Margin derecho de CabeceraScrollViewer), así que los offsets coinciden.
        private void FilasScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.HorizontalChange == 0 && e.ExtentWidthChange == 0 && e.ViewportWidthChange == 0)
                return;

            CabeceraScrollViewer.ScrollToHorizontalOffset(FilasScrollViewer.HorizontalOffset);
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

            if (ilegibles.Count > 0)
            {
                MessageBox.Show(
                    $"Hay {ilegibles.Count} líneas del archivo de resultados que no se pueden leer y no se muestran " +
                    "(siguen en el archivo). La primera es:\n\n" + ilegibles[0],
                    "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ActualizarPagina()
        {
            GestionesStackPanel.Children.Clear();
            LlenarStackPanel(gestiones);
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
                File.WriteAllText(
                    Archivos.RutaConfiguracion,
                    JsonConvert.SerializeObject(Global.GlobalConfiguration, Formatting.Indented),
                    Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se pudo guardar el tamaño de paginación en appsettings.json.");
            }
        }


        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            
            Dispatcher.Invoke(new Action(() => {
                Console.WriteLine("¡Temporizador activado en {0}!", e.SignalTime);
                for (int i = 0; i < 8; i++)
                {
                    Debug.WriteLine(((Grid)GestionesStackPanel.Children[0]).ColumnDefinitions[i].ActualWidth);
                }

                LlenarStackPanel(gestiones);

            }));
            
        }
    }
}
