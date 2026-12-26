using ContadorAsesoria.Model;
using ContadorAsesoria.Tests;
using ContadorAsesoria.Windows;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.DirectoryServices.ActiveDirectory;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace ContadorAsesoria.Views
{
    /// <summary>
    /// Interaction logic for MainView.xaml
    /// </summary>
    public partial class MainView : System.Windows.Controls.UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();


        List<Gestion> gestionesRecientes = new List<Gestion>();

        private Border? EmpresaSeleccionada = null;
        private Empresa? empresaSeleccionada;
        private Border? _TipoSeleccionado = null;
        private Tipo? tipoSeleccionado;
        private static readonly SolidColorBrush SelectionBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xF1, 0xFC));
        private static readonly SolidColorBrush AccentBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x6E, 0xBE));
        private static readonly SolidColorBrush PillBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF2, 0xF7));
        private static readonly SolidColorBrush HoverBrush = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xFB));

        private GestionEnCurso _gestionEnCursoWindow;


        public delegate void FinHandler(Gestion? g);
        public static FinHandler? FinEvent;

        public delegate void UpdateUIHandler();
        public static UpdateUIHandler? UpdateUIEvent;



        public MainView()
        {
            InitializeComponent();

            UpdateUIEvent += ReloadEmpresasTipos;
            IsVisibleChanged += MainView_IsVisibleChanged;

            DataStore.Instance.Refresh();

            FillEmpresaStackPanel(new List<Empresa>(DataStore.Instance.Empresas));

            FillTiposStackPanel(new List<Tipo>(DataStore.Instance.Tipos));
        }

        private void MainView_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true)
                RefrescarRecientesYAjustar();
        }


        /// <summary>Vuelve a la ventana principal. Con null, la gestión se ha descartado.</summary>
        private void FinGestion(Gestion? g)
        {
            FinEvent = null;
            if (g != null)
                GuardarGestion(g, preguntar: true);

            // Al hacerse visible, la vista vuelve a leer las gestiones recientes.
            Global.mainWindow.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// Guarda una gestión terminada. Si el archivo no se puede escribir (por ejemplo, porque está
        /// abierto en Excel) permite reintentar y, en último caso, la deja en un archivo de rescate.
        /// </summary>
        public static void GuardarGestion(Gestion g, bool preguntar)
        {
            while (true)
            {
                try
                {
                    g.Agregar(Global.GlobalConfiguration.ruta_archivo_resultados);
                    return;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "No se pudo guardar la gestión.");
                    if (!preguntar || MessageBox.Show(
                            "No se ha podido guardar la gestión.\n" + ex.Message +
                            "\n\nSi tiene abierto el archivo de resultados, ciérrelo. ¿Volver a intentarlo?",
                            "Error", MessageBoxButton.YesNo, MessageBoxImage.Error) != MessageBoxResult.Yes)
                    {
                        break;
                    }
                }
            }

            string rescate = System.IO.Path.Combine(Archivos.CarpetaLocal, "gestiones_sin_guardar.txt");
            System.IO.Directory.CreateDirectory(Archivos.CarpetaLocal);
            System.IO.File.AppendAllText(rescate, g.ALinea() + Environment.NewLine);
            if (preguntar)
                MessageBox.Show("La gestión se ha dejado en:\n" + rescate, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
        }


        public void ReloadEmpresasTipos()
        {
            DataStore.Instance.Refresh();

            FillEmpresaStackPanel(new List<Empresa>(DataStore.Instance.Empresas));

            FillTiposStackPanel(new List<Tipo>(DataStore.Instance.Tipos));
        }



        public void FillEmpresaStackPanel(List<Empresa> empresas)
        {
            try
            {
                EmpresasStackPanel.Children.Clear();

                foreach (var empresa in empresas)
                {
                    Grid grid = new Grid();

                    //grid.Margin = new Thickness(0, 2, 0, 2);
                    grid.Background = Brushes.Transparent;
                    //grid.MouseDown += Empresa_MouseDown;

                    RenderOptions.SetEdgeMode(grid, EdgeMode.Aliased);

                    // Definir las columnas
                    ColumnDefinition columna1 = new ColumnDefinition();
                    ColumnDefinition columna2 = new ColumnDefinition();

                    columna1.Width = new GridLength(80, GridUnitType.Pixel);
                    //columna2.Width = new GridLength(5, GridUnitType.Star); // Establecer el ancho de la segunda columna

                    // Agregar las columnas al Grid
                    grid.ColumnDefinitions.Add(columna1);
                    grid.ColumnDefinitions.Add(columna2);

                    // Crear los TextBlocks
                    TextBlock textBlock1 = new TextBlock();
                    textBlock1.Text = empresa.Abreviatura;
                    textBlock1.FontSize = 12;
                    textBlock1.FontWeight = FontWeights.SemiBold;
                    textBlock1.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
                    textBlock1.VerticalAlignment = VerticalAlignment.Center;

                    Border abrevPill = new Border();
                    abrevPill.Background = PillBrush;
                    abrevPill.CornerRadius = new CornerRadius(6);
                    abrevPill.Padding = new Thickness(7, 3, 7, 3);
                    abrevPill.Margin = new Thickness(5, 2, 6, 4);
                    abrevPill.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                    abrevPill.VerticalAlignment = VerticalAlignment.Center;
                    abrevPill.Child = textBlock1;

                    TextBlock textBlock2 = new TextBlock();
                    textBlock2.Text = empresa.Nombre;
                    textBlock2.FontSize = 14;
                    textBlock2.Margin = new Thickness(5, 2, 0, 4); // Establecer el margen arriba y abajo

                    Grid.SetColumn(textBlock2, 1); // Establecer la posición del TextBlock en la segunda columna

                    // Agregar los TextBlocks al Grid
                    grid.Children.Add(abrevPill);
                    grid.Children.Add(textBlock2);


                    Border border = new Border();
                    border.Child = grid;
                    border.Tag = empresa;
                    border.Background = Brushes.Transparent;
                    border.BorderBrush = Brushes.Transparent;
                    border.BorderThickness = new Thickness(3, 0, 0, 0);
                    border.MouseDown += Empresa_MouseDown;
                    border.MouseEnter += Item_MouseEnter;
                    border.MouseLeave += Item_MouseLeave;
                    border.Cursor = System.Windows.Input.Cursors.Hand;
                    border.CornerRadius = new CornerRadius(8);
                    // Sin margen: los elementos de la lista quedan pegados (antes los 2+2 px de
                    // margen vertical dejaban un hueco donde el cursor volvía a la flecha).
                    // El padding lo compensa (4+2) para mantener la misma separación entre textos.
                    border.Padding = new Thickness(6, 6, 6, 6);
                    border.Margin = new Thickness(0);

                    // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                    EmpresasStackPanel.Children.Add(border);

                }

                ActualizarIniciarBtn();
            }
            catch (Exception ex)
            {
                Logger.Error("FillEmpresaStackPanel: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al rellenar el panel con las empresas\n "+ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }

        public void FillTiposStackPanel(List<Tipo> tipos)
        {
            try
            {
                TiposStackPanel.Children.Clear();

                foreach (var tipo in tipos)
                {
                    Grid grid = new Grid();

                    //grid.Margin = new Thickness(0, 2, 0, 2);
                    grid.Background = Brushes.Transparent;
                    //grid.MouseDown += tipo_MouseDown;

                    RenderOptions.SetEdgeMode(grid, EdgeMode.Aliased);

                    // Definir las columnas
                    ColumnDefinition columna1 = new ColumnDefinition();
                    ColumnDefinition columna2 = new ColumnDefinition();

                    columna1.Width = new GridLength(80, GridUnitType.Pixel);
                    //columna2.Width = new GridLength(5, GridUnitType.Star); // Establecer el ancho de la segunda columna

                    // Agregar las columnas al Grid
                    grid.ColumnDefinitions.Add(columna1);
                    grid.ColumnDefinitions.Add(columna2);

                    // Crear los TextBlocks
                    TextBlock textBlock1 = new TextBlock();
                    textBlock1.Text = tipo.Abreviatura;
                    textBlock1.FontSize = 12;
                    textBlock1.FontWeight = FontWeights.SemiBold;
                    textBlock1.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
                    textBlock1.VerticalAlignment = VerticalAlignment.Center;

                    Border abrevPill = new Border();
                    abrevPill.Background = PillBrush;
                    abrevPill.CornerRadius = new CornerRadius(6);
                    abrevPill.Padding = new Thickness(7, 3, 7, 3);
                    abrevPill.Margin = new Thickness(5, 2, 6, 4);
                    abrevPill.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                    abrevPill.VerticalAlignment = VerticalAlignment.Center;
                    abrevPill.Child = textBlock1;

                    TextBlock textBlock2 = new TextBlock();
                    textBlock2.Text = tipo.Nombre;
                    textBlock2.FontSize = 14;
                    textBlock2.Margin = new Thickness(5, 2, 0, 4); // Establecer el margen arriba y abajo

                    Grid.SetColumn(textBlock2, 1); // Establecer la posición del TextBlock en la segunda columna

                    // Agregar los TextBlocks al Grid
                    grid.Children.Add(abrevPill);
                    grid.Children.Add(textBlock2);


                    Border border = new Border();
                    border.Child = grid;
                    border.Tag = tipo;
                    border.Background = Brushes.Transparent;
                    border.BorderBrush = Brushes.Transparent;
                    border.BorderThickness = new Thickness(3, 0, 0, 0);
                    border.MouseDown += Tipo_MouseDown;
                    border.MouseEnter += Item_MouseEnter;
                    border.MouseLeave += Item_MouseLeave;
                    border.Cursor = System.Windows.Input.Cursors.Hand;
                    border.CornerRadius = new CornerRadius(8);
                    // Sin margen: los elementos de la lista quedan pegados (antes los 2+2 px de
                    // margen vertical dejaban un hueco donde el cursor volvía a la flecha).
                    // El padding lo compensa (4+2) para mantener la misma separación entre textos.
                    border.Padding = new Thickness(6, 6, 6, 6);
                    border.Margin = new Thickness(0);

                    // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                    TiposStackPanel.Children.Add(border);

                }

                ActualizarIniciarBtn();
            }
            catch (Exception ex)
            {
                Logger.Error("FillTiposStackPanel" + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al llenar el panel con los tipos.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            
        }


        private void GestionesRecientesStackPanel_Loaded(object sender, RoutedEventArgs e)
        {
            RefrescarRecientesYAjustar();
        }

        private void RefrescarRecientesYAjustar()
        {
            try
            {
                gestionesRecientes = Gestion.LeerRecientes(Global.GlobalConfiguration.ruta_archivo_resultados, Global.GlobalConfiguration.gestiones_recientes);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudieron leer las gestiones recientes.");
                gestionesRecientes = new List<Gestion>();
            }

            LlenarGestionesRecientesStackPanel(gestionesRecientes);

            // Medir ya el layout real antes de calcular, sin depender del turno del dispatcher.
            NuevaGestion_MainGrid.UpdateLayout();
            AjustarAlturaVentana();
        }

        private void AjustarAlturaVentana()
        {
            // Ajuste manual (px): si la ventana queda más alta de lo necesario,
            // pon un valor negativo (p. ej. -20); si se queda corta y sale
            // scroll, ponlo positivo.
            const double AjusteAlturaExtra = 80;

            try
            {
                if (Global.mainWindow == null || Global.mainWindow.Content is not FrameworkElement contenidoVentana)
                    return;

                double cromo = Global.mainWindow.ActualHeight - contenidoVentana.ActualHeight;
                // OJO: ActualHeight del grid nunca baja del alto visible por estar
                // dentro del ScrollViewer; DesiredSize sí refleja el contenido real.
                double necesario = NuevaGestion_MainGrid.DesiredSize.Height
                    + PageScrollViewer.Padding.Top + PageScrollViewer.Padding.Bottom
                    + cromo + AjusteAlturaExtra;
                double maximo = SystemParameters.WorkArea.Height - 40;
                if (necesario > maximo)
                    necesario = maximo;
                Logger.Info($"AjustarAlturaVentana: recientes={gestionesRecientes.Count} grid={NuevaGestion_MainGrid.DesiredSize.Height:F0} ventana={necesario:F0}");
                if (Math.Abs(Global.mainWindow.Height - necesario) > 1)
                    Global.mainWindow.Height = necesario;
            }
            catch (Exception ex)
            {
                Logger.Error("AjustarAlturaVentana: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        public void LlenarGestionesRecientesStackPanel(List<Gestion> gestiones)
        {
            try
            {
                GestionesRecientesStackPanel.Children.Clear();
                foreach (var gestion in gestiones)
                {
                    //Gestion gestion = gestiones[num];
                    Grid grid = new Grid();
                    //grid.Margin = new Thickness(0, 2, 0, 2);
                    grid.Background = Brushes.Transparent;
                    grid.Height = 30;
                    //grid.MouseDown += Empresa_MouseDown;

                    RenderOptions.SetEdgeMode(grid, EdgeMode.Aliased);

                    ColumnDefinition columna;
                    for (int i = 0; i < 6; i++)
                    {
                        columna = new ColumnDefinition();

                        if (i == 1)
                        {
                            columna.Width = new GridLength(100, GridUnitType.Pixel);
                        }

                        if (i == 2)
                        {
                            columna.Width = new GridLength(150, GridUnitType.Pixel);
                        }

                        if (i == 3)
                        {
                            columna.Width = new GridLength(155, GridUnitType.Pixel);
                        }

                        if (i == 4)
                        {
                            columna.Width = new GridLength(120, GridUnitType.Pixel);
                        }

                        if (i == 5)
                        {
                            columna.Width = new GridLength(110, GridUnitType.Pixel);
                        }


                        //columna.Width = new GridLength(0,GridUnitType.Auto);

                        grid.ColumnDefinitions.Add(columna);
                    }

                    // Realizar la medición y disposición del Grid
                    //grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    //grid.Arrange(new Rect(0, 0, grid.DesiredSize.Width, grid.DesiredSize.Height));


                    TextBlock textBlock;

                    for (int j = 0; j < 6; j++)
                    {
                        if (j == 5)
                        {
                            if (gestion.Cobrar)
                            {
                                Border pill = new Border();
                                pill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EAF6EC"));
                                pill.CornerRadius = new CornerRadius(10);
                                pill.Padding = new Thickness(10, 2, 10, 2);
                                pill.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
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
                            textBlock.Text = gestion.TiempoTotal;

                        textBlock.FontSize = 14;
                        if (j == 0)
                            textBlock.Margin = new Thickness(10, 0, 0, 0); // Establecer el margen arriba y abajo
                        else
                            textBlock.Margin = new Thickness(0); // Establecer el margen arriba y abajo

                        textBlock.Padding = new Thickness(0);
                        textBlock.VerticalAlignment = VerticalAlignment.Center;
                        if (j != 0)
                            textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
                        textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
                        Grid.SetColumn(textBlock, j); // Establecer la posición del TextBlock en la segunda columna

                        // Agregar los TextBlocks al Grid
                        grid.Children.Add(textBlock);
                    }

                    Border border = new Border();
                    border.Child = grid;
                    border.Background = Brushes.Transparent;
                    border.MouseEnter += Border_MouseEnter;
                    border.MouseLeave += Border_MouseLeave;
                    border.MouseDown += Border_MouseDown;
                    border.CornerRadius = new CornerRadius(8);
                    border.Padding = new Thickness(4, 0, 4, 0);

                    // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                    GestionesRecientesStackPanel.Children.Add(border);

                }
            }
            catch (Exception ex)
            {
                Logger.Error("LlenarGestionesRecientesStackPanel: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al llenar el panel de gestiones recientes.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void Border_MouseEnter(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;
            border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1F5FB"));
        }

        private void Border_MouseLeave(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;
            border.Background = Brushes.Transparent;
        }

        private void Border_MouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
                {
                    Border border = sender as Border;
                    int i;
                    for (i = 0; i < GestionesRecientesStackPanel.Children.Count; i++)
                    {
                        if (GestionesRecientesStackPanel.Children[i].Equals(border))
                        {
                            break;
                        }
                    }

                    empresaTB.Text = gestionesRecientes[i].Empresa.Nombre;
                    tipoTB.Text = gestionesRecientes[i].Tipo.Nombre;
                    comentarioTB.Text = gestionesRecientes[i].Comentario;

                    if (gestionesRecientes[i].Cobrar)
                        CobrarCB.IsChecked = true;
                    else
                        CobrarCB.IsChecked = false;

                    empresaTB.Foreground = Brushes.Black;
                    tipoTB.Foreground = Brushes.Black;
                    if (!comentarioTB.Text.Equals(String.Empty))
                        comentarioTB.Foreground = Brushes.Black;

                    empresaTB_KeyUp(null, null);
                    tipoTB_KeyUp(null, null);

                }
            }
            catch (Exception ex)
            {
                Logger.Error("Border_MouseDown: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            
        }



        private void MarcarBordeSeleccionado(Border border, bool seleccionado)
        {
            if (border == null) return;

            if (seleccionado)
            {
                border.Background = SelectionBrush;
                border.BorderBrush = AccentBrush;
            }
            else
            {
                border.Background = Brushes.Transparent;
                border.BorderBrush = Brushes.Transparent;
            }

            if (border.Child is Grid grid && grid.Children.Count > 0
                && grid.Children[0] is Border pill && pill.Child is TextBlock abrev)
            {
                if (seleccionado)
                {
                    pill.Background = Brushes.White;
                    abrev.Foreground = AccentBrush;
                }
                else
                {
                    pill.Background = PillBrush;
                    abrev.ClearValue(TextBlock.ForegroundProperty);
                }
            }
        }

        private void Item_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Border border && border != EmpresaSeleccionada && border != _TipoSeleccionado)
                border.Background = HoverBrush;
        }

        private void Item_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Border border && border != EmpresaSeleccionada && border != _TipoSeleccionado)
                border.Background = Brushes.Transparent;
        }

        private void Empresa_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            if (border == null) return;

            if (EmpresaSeleccionada == border)
            {
                MarcarBordeSeleccionado(border, false);
                EmpresaSeleccionada = null;
                empresaSeleccionada = null;
            }
            else
            {
                if (EmpresaSeleccionada != null)
                    MarcarBordeSeleccionado(EmpresaSeleccionada, false);
                MarcarBordeSeleccionado(border, true);
                EmpresaSeleccionada = border;
                empresaSeleccionada = border.Tag as Empresa;
            }

            ActualizarIniciarBtn();
        }

        private void Tipo_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            if (border == null) return;

            if (_TipoSeleccionado == border)
            {
                MarcarBordeSeleccionado(border, false);
                _TipoSeleccionado = null;
                tipoSeleccionado = null;
            }
            else
            {
                if (_TipoSeleccionado != null)
                    MarcarBordeSeleccionado(_TipoSeleccionado, false);
                MarcarBordeSeleccionado(border, true);
                _TipoSeleccionado = border;
                tipoSeleccionado = border.Tag as Tipo;
            }

            ActualizarIniciarBtn();
        }

        private void empresaTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (empresaClearBtn == null) return;
            empresaClearBtn.Visibility = !string.IsNullOrEmpty(empresaTB.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            ActualizarIniciarBtn();
        }

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (tipoClearBtn == null) return;
            tipoClearBtn.Visibility = !string.IsNullOrEmpty(tipoTB.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            ActualizarIniciarBtn();
        }

        private void empresaClearBtn_Click(object sender, RoutedEventArgs e)
        {
            empresaTB.Clear();
            empresaTB.Focus();
            empresaTB_KeyUp(null, null);
        }

        private void tipoClearBtn_Click(object sender, RoutedEventArgs e)
        {
            tipoTB.Clear();
            tipoTB.Focus();
            tipoTB_KeyUp(null, null);
        }

        private void comentarioTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (comentarioClearBtn == null) return;
            comentarioClearBtn.Visibility = !string.IsNullOrEmpty(comentarioTB.Text)
                ? Visibility.Visible : Visibility.Collapsed;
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
            {
                // Marca el CheckBox
                CobrarCB.IsChecked = !CobrarCB.IsChecked;
            }
        }
        private void empresaTB_KeyUp(object sender, KeyEventArgs e)
        {
            if(EmpresaSeleccionada != null)
            {
                MarcarBordeSeleccionado(EmpresaSeleccionada, false);
                EmpresaSeleccionada = null;
                empresaSeleccionada = null;
            }


            //Debug.WriteLine(empresaTB.Text);

            List<Empresa> empresasFiltrado = new List<Empresa>();

            foreach(var empresa in DataStore.Instance.Empresas)
            {
                string abreviaturaNombre = empresa.Abreviatura + " " + empresa.Nombre;
                if (abreviaturaNombre.Contains(empresaTB.Text, StringComparison.OrdinalIgnoreCase))
                {
                    empresasFiltrado.Add(empresa);
                }
            }

            FillEmpresaStackPanel(empresasFiltrado);

            if (e?.Key == Key.Enter && empresasFiltrado.Count == 1)
            {
                empresaSeleccionada = empresasFiltrado[0];
                empresaTB.Text = empresaSeleccionada.Nombre;
                empresaTB.Foreground = Brushes.Black;
                if (EmpresasStackPanel.Children[0] is Border empresaBorder)
                    empresaBorder.Tag = empresaSeleccionada;
            }
        }

        private void tipoTB_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if(_TipoSeleccionado != null)
            {
                MarcarBordeSeleccionado(_TipoSeleccionado, false);
                _TipoSeleccionado = null;
                tipoSeleccionado = null;
            }

            List<Tipo> tiposFiltrado = new List<Tipo>();

            foreach (var tipo in DataStore.Instance.Tipos)
            {
                string abreviaturaNombre = tipo.Abreviatura + " " + tipo.Nombre;
                if (abreviaturaNombre.Contains(tipoTB.Text, StringComparison.OrdinalIgnoreCase))
                {
                    tiposFiltrado.Add(tipo);
                }
            }

            FillTiposStackPanel(tiposFiltrado);

            if (e?.Key == Key.Enter && tiposFiltrado.Count == 1)
            {
                tipoSeleccionado = tiposFiltrado[0];
                tipoTB.Text = tipoSeleccionado.Nombre;
                tipoTB.Foreground = Brushes.Black;
                if (TiposStackPanel.Children[0] is Border tipoBorder)
                    tipoBorder.Tag = tipoSeleccionado;
            }

        }

        private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            /*if (e.NewSize.Width < 1100)
            {
                foreach (var col in columnas)
                {
                    col.Width = new GridLength( (e.NewSize.Width * 90) / 1280, GridUnitType.Pixel);
                }
            }*/
            
        }

        /// <summary>
        /// Habilita "Iniciar gestión" solo cuando hay una empresa y un tipo resueltos
        /// (seleccionados en la lista, o escritos y coincidentes con uno existente).
        /// </summary>
        private void ActualizarIniciarBtn()
        {
            if (IniciarBtn == null) return;

            IniciarBtn.IsEnabled =
                !string.IsNullOrEmpty(ObtenerAbreviaturaEmpresaSeleccionada()) &&
                !string.IsNullOrEmpty(ObtenerAbreviaturaTipoSeleccionado());
        }

        private string? ObtenerAbreviaturaEmpresaSeleccionada()
        {
            if (EmpresaSeleccionada != null)
                return (EmpresaSeleccionada.Tag as Empresa)?.Abreviatura.ToLower();

            if (EmpresasStackPanel.Children.Count == 1)
            {
                var border = EmpresasStackPanel.Children[0] as Border;
                var empresa = border?.Tag as Empresa;
                if (empresa != null)
                    return empresa.Abreviatura.ToLower();

                if (border?.Child is Grid grid
                    && grid.Children.Count > 0 && grid.Children[0] is Border pill
                    && pill.Child is TextBlock tb)
                {
                    return tb.Text.ToLower();
                }

                return null;
            }

            if (!string.IsNullOrWhiteSpace(empresaTB.Text))
            {
                foreach (var empresa in Global.EmpresasGlobal)
                {
                    if (empresaTB.Text.Equals(empresa.Abreviatura, StringComparison.OrdinalIgnoreCase)
                        || empresaTB.Text.Equals(empresa.Nombre, StringComparison.OrdinalIgnoreCase))
                    {
                        return empresa.Abreviatura.ToLower();
                    }
                }
            }

            return null;
        }

        private string? ObtenerAbreviaturaTipoSeleccionado()
        {
            if (_TipoSeleccionado != null)
                return (_TipoSeleccionado.Tag as Tipo)?.Abreviatura.ToLower();

            if (TiposStackPanel.Children.Count == 1)
            {
                var border = TiposStackPanel.Children[0] as Border;
                var tipo = border?.Tag as Tipo;
                if (tipo != null)
                    return tipo.Abreviatura.ToLower();

                if (border?.Child is Grid grid
                    && grid.Children.Count > 0 && grid.Children[0] is Border pill
                    && pill.Child is TextBlock tb)
                {
                    return tb.Text.ToLower();
                }

                return null;
            }

            if (!string.IsNullOrWhiteSpace(tipoTB.Text))
            {
                foreach (var tipo in Global.TiposGlobal)
                {
                    if (tipoTB.Text.Equals(tipo.Abreviatura, StringComparison.OrdinalIgnoreCase)
                        || tipoTB.Text.Equals(tipo.Nombre, StringComparison.OrdinalIgnoreCase))
                    {
                        return tipo.Abreviatura.ToLower();
                    }
                }
            }

            return null;
        }

        private void IniciarBtn_Click(object sender, RoutedEventArgs e)
        {

            try
            {
                string? abreviatura_empresa = ObtenerAbreviaturaEmpresaSeleccionada();
                if (string.IsNullOrEmpty(abreviatura_empresa))
                    return;
                Debug.WriteLine("Empresa seleccionada - " + abreviatura_empresa);

                string? abreviatura_tipo = ObtenerAbreviaturaTipoSeleccionado();
                if (string.IsNullOrEmpty(abreviatura_tipo))
                    return;
                Debug.WriteLine("Tipo seleccionado - " + abreviatura_tipo);
                


                Gestion gestion = new Gestion();

                gestion.Usuario = Global.GlobalConfiguration.usuario;

                gestion.Empresa = BuscarEmpresaPorAbreviatura(abreviatura_empresa);
                if (gestion.Empresa == null)
                {
                    MessageBox.Show("Empresa no encontrada");
                    return;
                }

                gestion.Tipo = BuscarTipoPorAbreviatura(abreviatura_tipo);
                if (gestion.Tipo == null)
                    return;
                gestion.FechaInicio = DateTime.Now;
                if (string.IsNullOrWhiteSpace(comentarioTB.Text))
                    gestion.Comentario = String.Empty;
                else
                    gestion.Comentario = comentarioTB.Text;
                gestion.Cobrar = CobrarCB.IsChecked.Value;

                AbrirGestionEnCurso(GestionPendiente.Crear(gestion));
            }
            catch (Exception ex)
            {
                Logger.Error("IniciarBtn_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void AbrirGestionEnCurso(GestionPendiente pendiente)
        {
            _gestionEnCursoWindow = new GestionEnCurso(pendiente, Screen.FromPoint(new System.Drawing.Point((int)Global.mainWindow.Left, (int)Global.mainWindow.Top + (int)Global.mainWindow.Height)));

            // Asignación, no "+=": una suscripción repetida guardaría la gestión dos veces.
            FinEvent = FinGestion;
            _gestionEnCursoWindow.Show();
            Global.mainWindow.Visibility = Visibility.Hidden;
        }

        /// <summary>Sigue con una gestión que se quedó a medias al cerrarse el programa.</summary>
        public void ContinuarGestion(GestionPendiente pendiente)
        {
            pendiente.Continuar(DateTime.Now);
            AbrirGestionEnCurso(pendiente);
        }

        /// <summary>Guarda una gestión que se quedó a medias, terminada en su último registro.</summary>
        public void GuardarRecuperada(GestionPendiente pendiente)
        {
            GuardarGestion(pendiente.Terminar(), preguntar: true);
            pendiente.Borrar();
            RefrescarRecientesYAjustar();
        }


        public Empresa BuscarEmpresaPorAbreviatura(string abreviatura)
        {

            foreach(var empresa in Global.EmpresasGlobal)
            {
                if(empresa.Abreviatura.ToLower().Equals(abreviatura.ToLower()))
                    return empresa;
            }

            return null;
        }

        public Tipo BuscarTipoPorAbreviatura(string abreviatura)
        {

            foreach (var tipo in Global.TiposGlobal)
            {
                if (tipo.Abreviatura.ToLower().Equals(abreviatura.ToLower()))
                    return tipo;
            }

            return null;
        }

        private void GroupBox_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            //Grid gp = sender as Grid;

            /*if(gp.ActualHeight + 20 < Global.mainWindow.ActualHeight)
                Global.mainWindow.Height = gp.ActualHeight + 20;*/
            //Debug.WriteLine(gp.ActualWidth + " - " + gp.ActualHeight);
            //Debug.WriteLine(gp.ActualHeight);
        }

        
    }
}
