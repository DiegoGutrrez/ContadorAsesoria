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

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>
    /// Interaction logic for Gestiones.xaml
    /// </summary>
    public partial class Gestiones : UserControl
    {
        List<ColumnDefinition> columnas = new List<ColumnDefinition>();
        List<Gestion> gestiones = new List<Gestion>();
        private int gestionesPorPagina = 100;
        private int paginaActual;
        private string? rutaCargada;
        private DateTime fechaModificacionCargadaUtc;
        private int columnaOrdenada = 4;
        private bool ordenAscendente;
        private bool primerClickPendiente = true;
        private bool inicializandoTamañoPagina;

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        Grid grid;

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


        public delegate void GestionModificadaHandler(Gestion g,int num);
        public static GestionModificadaHandler GestionModificadaEvent;

        public Gestiones()
        {
            InitializeComponent();

            GestionModificadaEvent += GestionModificada;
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


        private void GestionModificada(Gestion g, int num)
        {
            gestiones[num] = g;  
            gestiones.Reverse();
            Gestion.GuardarEnArchivo(gestiones,Global.GlobalConfiguration.ruta_archivo_resultados);

            gestiones = new List<Gestion>();
            ObtenerGestiones();
            GestionesStackPanel.Children.Clear();
            LlenarStackPanel(gestiones);
        }


        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }


        public void ObtenerGestiones()
        {
            gestiones = new List<Gestion>();
            var lines = File.ReadAllLines(Global.GlobalConfiguration.ruta_archivo_resultados, Encoding.UTF8);

            bool primera = true;
            foreach(var line in lines)
            {
                if (primera)
                {
                    primera = false;
                    continue;
                }
                    
                
                var atributos = line.Split('\t');

                Gestion gestion = new Gestion();
                gestion.Usuario = atributos[0];
                gestion.Empresa = new Empresa();
                gestion.Empresa.Nombre = atributos[2];
                gestion.Empresa.NIF = atributos[3];
                gestion.Tipo = new Tipo();
                gestion.Tipo.Nombre = atributos[4];
                if(atributos[5] == "SI")
                    gestion.Cobrar = true;
                else
                    gestion.Cobrar = false;

                DateTime fechaInicio, fechaFin;
                if (!DateTime.TryParseExact(atributos[6], "dd-MM-yyyy HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out fechaInicio))
                {
                    Logger.Warn("Error al cargar la fecha de inicio: "+line);
                    MessageBox.Show("Error al cargar la fecha de inicio: " + atributos[6] + "\n\n ID:" + atributos[1], "Error", MessageBoxButton.OK);
                    continue;
                }
                if (!DateTime.TryParseExact(atributos[7], "dd-MM-yyyy HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out fechaFin))
                {
                    MessageBox.Show("Error al cargar la fecha de fin: " + atributos[7] + "\n\n ID:" + atributos[1], "Error", MessageBoxButton.OK);
                    continue;
                }

                gestion.FechaInicio = fechaInicio;
                gestion.FechaFin = fechaFin;
                gestion.TiempoTotal = atributos[8];
                gestion.Comentario = atributos[9];

                gestiones.Add(gestion);

                
            }

            gestiones.Reverse();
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
                this.grid = grid;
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
                        columna.Width = new GridLength(75, GridUnitType.Pixel);
                    }
                        
                    if (i == 4)
                    {
                        columna.Width = new GridLength(155, GridUnitType.Pixel);
                    }
                        
                    if (i == 5)
                    {
                        columna.Width = new GridLength(155, GridUnitType.Pixel);
                    }
                        
                    if (i == 6)
                    {
                        columna.Width = new GridLength(120, GridUnitType.Pixel);
                    }
                        
                    if (i == 7)
                    {
                        columna.MinWidth = 120;
                        //columna.Width = new GridLength(175, GridUnitType.Pixel);
                        //columna.Width = new GridLength(150, GridUnitType.Pixel);
                    }
                        

                    //columna.Width = new GridLength(0,GridUnitType.Auto);

                    columnas.Add(columna);

                    grid.ColumnDefinitions.Add(columna);
                }

                // Realizar la medición y disposición del Grid
                grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                grid.Arrange(new Rect(0, 0, grid.DesiredSize.Width, grid.DesiredSize.Height));

                

                TextBlock textBlock;

                for (int j = 0; j < 8; j++)
                {
                    textBlock = new TextBlock();

                    if (j == 0)
                        textBlock.Text = gestion.Empresa.Nombre;
                    if (j == 1)
                        textBlock.Text = gestion.Empresa.NIF;
                    if (j == 2)
                        textBlock.Text = gestion.Tipo.Nombre;
                    if (j == 3)
                    {
                        if (gestion.Cobrar)
                            textBlock.Text = "SI";
                        else
                            textBlock.Text = "NO";
                    }
                    if (j == 4)
                        textBlock.Text = gestion.FechaInicio.ToString("dd-MM-yyyy HH:mm:ss");
                    if (j == 5)
                        textBlock.Text = gestion.FechaFin.ToString("dd-MM-yyyy HH:mm:ss");
                    if (j == 6)
                        textBlock.Text = gestion.TiempoTotal;
                    if (j == 7)
                        textBlock.Text = gestion.Comentario;

                    textBlock.FontSize = 14;
                    if (j == 0)
                        textBlock.Margin = new Thickness(10,0,0,0); // Establecer el margen arriba y abajo
                    else
                        textBlock.Margin = new Thickness(0); // Establecer el margen arriba y abajo

                    textBlock.Padding = new Thickness(0);
                    textBlock.VerticalAlignment = VerticalAlignment.Center;
                    if(j!=0)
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
                border.CornerRadius = new CornerRadius(5);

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
            border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ebebeb"));
        }

        private void Border_MouseLeave(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;
            // Código que se ejecutará cuando el mouse entre en el Border
            border.Background = Brushes.Transparent;
        }

        private async void Border_MouseDown(object sender, MouseButtonEventArgs e)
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
                ModificarGestion modificarGestion = new ModificarGestion(gestiones[indiceGlobal], indiceGlobal);

                modificarGestion.Owner = Global.mainWindow;

                modificarGestion.ShowDialog();

                await CargarGestionesAsync(force: true);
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
                || columna is not (0 or 1 or 4 or 6))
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

            IEnumerable<Gestion> ordenadas = columna switch
            {
                0 => ordenAscendente
                    ? gestiones.OrderBy(g => g.Empresa?.Nombre)
                    : gestiones.OrderByDescending(g => g.Empresa?.Nombre),
                1 => ordenAscendente
                    ? gestiones.OrderBy(g => g.Empresa?.NIF)
                    : gestiones.OrderByDescending(g => g.Empresa?.NIF),
                4 => ordenAscendente
                    ? gestiones.OrderBy(g => g.FechaInicio)
                    : gestiones.OrderByDescending(g => g.FechaInicio),
                6 => ordenAscendente
                    ? gestiones.OrderBy(g => ParseTiempo(g.TiempoTotal))
                    : gestiones.OrderByDescending(g => ParseTiempo(g.TiempoTotal)),
                _ => gestiones
            };

            gestiones = ordenadas.ToList();
            paginaActual = 0;
            ActualizarPagina();
            ActualizarIndicadoresOrden();
        }

        private static TimeSpan ParseTiempo(string? tiempo)
        {
            return TimeSpan.TryParse(tiempo, out TimeSpan resultado)
                ? resultado
                : TimeSpan.Zero;
        }

        private void ActualizarIndicadoresOrden()
        {
            if (gestionesGrid.Children.Count == 0
                || gestionesGrid.Children[0] is not Grid headerGrid)
            {
                return;
            }

            string[] nombres =
            {
                "Nombre empresa", "NIF", "Tipo", "Cobrar",
                "Fecha inicio", "Fecha fin", "Tiempo total", "Comentario"
            };

            foreach (var elemento in headerGrid.Children)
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

        private async void GridGestionesLoaded(object sender, RoutedEventArgs e)
        {
            await CargarGestionesAsync();
        }

        private async Task CargarGestionesAsync(bool force = false)
        {
            string ruta = Global.GlobalConfiguration.ruta_archivo_resultados;
            DateTime fechaModificacion = File.Exists(ruta)
                ? File.GetLastWriteTimeUtc(ruta)
                : DateTime.MinValue;

            if (!force
                && String.Equals(ruta, rutaCargada, StringComparison.OrdinalIgnoreCase)
                && fechaModificacion == fechaModificacionCargadaUtc)
            {
                return;
            }

            await Task.Run(ObtenerGestiones);
            gestiones = ordenAscendente
                ? gestiones.OrderBy(g => g.FechaInicio).ToList()
                : gestiones.OrderByDescending(g => g.FechaInicio).ToList();
            paginaActual = 0;
            ActualizarPagina();
            ActualizarIndicadoresOrden();
            rutaCargada = ruta;
            fechaModificacionCargadaUtc = fechaModificacion;
        }

        private void ActualizarPagina()
        {
            GestionesStackPanel.Children.Clear();
            LlenarStackPanel(gestiones);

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

        private void TamañoPaginaComboBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AplicarTamañoPagina(TamañoPaginaComboBox.Text, guardar: true);
                Keyboard.ClearFocus();
            }
        }

        private void AplicarTamañoPagina(string? valor, bool guardar = false)
        {
            if (!Int32.TryParse(valor, out int tamaño) || tamaño <= 0)
                return;

            gestionesPorPagina = tamaño;
            paginaActual = 0;
            TamañoPaginaComboBox.Text = tamaño.ToString();

            if (guardar)
            {
                Global.GlobalConfiguration.gestiones_por_pagina = tamaño;
                GuardarConfiguracion();
            }

            if (GestionesStackPanel != null)
                ActualizarPagina();
        }

        private void GuardarConfiguracion()
        {
            try
            {
                File.WriteAllText(
                    "appsettings.json",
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
