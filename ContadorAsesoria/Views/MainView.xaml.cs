using ContadorAsesoria.Model;
using ContadorAsesoria.Tests;
using ContadorAsesoria.Windows;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.DirectoryServices.ActiveDirectory;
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
        List <ColumnDefinition> columnas = new List<ColumnDefinition>();
        List<ColumnDefinition> columnasGestionesRecientes = new List<ColumnDefinition>();

        private Border? EmpresaSeleccionada = null;
        private Empresa? empresaSeleccionada;
        private Border? _TipoSeleccionado = null;
        private Tipo? tipoSeleccionado;

        private GestionEnCurso _gestionEnCursoWindow;


        public delegate void FinHandler(Gestion g);
        public static FinHandler FinEvent;

        public delegate void UpdateUIHandler();
        public static UpdateUIHandler? UpdateUIEvent;



        public MainView()
        {
            InitializeComponent();

            UpdateUIEvent += ReloadEmpresasTipos;

            DataStore.Instance.Refresh();

            FillEmpresaStackPanel(new List<Empresa>(DataStore.Instance.Empresas));

            FillTiposStackPanel(new List<Tipo>(DataStore.Instance.Tipos));
        }


        public void FinGestion(Gestion g)
        {
            FinEvent -= FinGestion;
            Global.mainWindow.Visibility = Visibility.Visible;
            //Logger.Info("Antes de guardar.");
            if (g.GuardarEnArchivo(Global.GlobalConfiguration.ruta_archivo_resultados))
            {
                GestionesRecientesStackPanel_Loaded(null, null);
            }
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
                    columnas.Add(columna1);
                    //columna2.Width = new GridLength(5, GridUnitType.Star); // Establecer el ancho de la segunda columna

                    // Agregar las columnas al Grid
                    grid.ColumnDefinitions.Add(columna1);
                    grid.ColumnDefinitions.Add(columna2);

                    // Crear los TextBlocks
                    TextBlock textBlock1 = new TextBlock();
                    textBlock1.Text = empresa.Abreviatura;
                    textBlock1.FontSize = 14;
                    textBlock1.Margin = new Thickness(5, 2, 0, 4); // Establecer el margen arriba y abajo

                    TextBlock textBlock2 = new TextBlock();
                    textBlock2.Text = empresa.Nombre;
                    textBlock2.FontSize = 14;
                    textBlock2.Margin = new Thickness(5, 2, 0, 4); // Establecer el margen arriba y abajo

                    Grid.SetColumn(textBlock2, 1); // Establecer la posición del TextBlock en la segunda columna

                    // Agregar los TextBlocks al Grid
                    grid.Children.Add(textBlock1);
                    grid.Children.Add(textBlock2);


                    Border border = new Border();
                    border.Child = grid;
                    border.Tag = empresa;
                    border.Background = Brushes.Transparent;
                    border.MouseDown += Empresa_MouseDown;
                    border.CornerRadius = new CornerRadius(5);

                    // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                    EmpresasStackPanel.Children.Add(border);

                }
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
                    columnas.Add(columna1);
                    //columna2.Width = new GridLength(5, GridUnitType.Star); // Establecer el ancho de la segunda columna

                    // Agregar las columnas al Grid
                    grid.ColumnDefinitions.Add(columna1);
                    grid.ColumnDefinitions.Add(columna2);

                    // Crear los TextBlocks
                    TextBlock textBlock1 = new TextBlock();
                    textBlock1.Text = tipo.Abreviatura;
                    textBlock1.FontSize = 14;
                    textBlock1.Margin = new Thickness(5, 2, 0, 4); // Establecer el margen arriba y abajo

                    TextBlock textBlock2 = new TextBlock();
                    textBlock2.Text = tipo.Nombre;
                    textBlock2.FontSize = 14;
                    textBlock2.Margin = new Thickness(5, 2, 0, 4); // Establecer el margen arriba y abajo

                    Grid.SetColumn(textBlock2, 1); // Establecer la posición del TextBlock en la segunda columna

                    // Agregar los TextBlocks al Grid
                    grid.Children.Add(textBlock1);
                    grid.Children.Add(textBlock2);


                    Border border = new Border();
                    border.Child = grid;
                    border.Tag = tipo;
                    border.Background = Brushes.Transparent;
                    border.MouseDown += Tipo_MouseDown;
                    border.CornerRadius = new CornerRadius(5);

                    // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                    TiposStackPanel.Children.Add(border);

                }
            }
            catch (Exception ex)
            {
                Logger.Error("FillTiposStackPanel" + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al llenar el panel con los tipos.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            
        }


        private void GestionesRecientesStackPanel_Loaded(object sender, RoutedEventArgs e)
        {
            gestionesRecientes = Gestion.ObtenerGestionesDeArchivoTabuladores(Global.GlobalConfiguration.ruta_archivo_resultados,true,Global.GlobalConfiguration.gestiones_recientes);

            if(gestionesRecientes.Count > 0 )
                LlenarGestionesRecientesStackPanel(gestionesRecientes);

            if(Global.GlobalConfiguration.gestiones_recientes >= 7)
            {
                Task.Run(() =>
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        Global.mainWindow.Height = NuevaGestion_MainGrid.ActualHeight + 145;
                    });
                });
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
                    for (int i = 0; i < 7; i++)
                    {
                        columna = new ColumnDefinition();
                        if (i == 0)
                        {
                            //columna.MinWidth = 250;
                            //columna.Width = new GridLength(300, GridUnitType.Pixel);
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


                        //columna.Width = new GridLength(0,GridUnitType.Auto);

                        columnasGestionesRecientes.Add(columna);

                        grid.ColumnDefinitions.Add(columna);
                    }

                    // Realizar la medición y disposición del Grid
                    //grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    //grid.Arrange(new Rect(0, 0, grid.DesiredSize.Width, grid.DesiredSize.Height));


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
                    border.CornerRadius = new CornerRadius(5);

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
            border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ebebeb"));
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



        private void Empresa_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;

            if(EmpresaSeleccionada != null)
            {
                EmpresaSeleccionada.Background = Brushes.Transparent;
            }

            if (border.Background == Brushes.Transparent && EmpresaSeleccionada != border)
            {
                border.Background = Brushes.LightGray;
                EmpresaSeleccionada = border;
                empresaSeleccionada = border.Tag as Empresa;
            }
            else
            {
                border.Background = Brushes.Transparent;
                EmpresaSeleccionada = null;
                empresaSeleccionada = null;
            }

        }

        private void Tipo_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;

            if (_TipoSeleccionado != null)
            {
                _TipoSeleccionado.Background = Brushes.Transparent;
            }



            if (border.Background == Brushes.Transparent && _TipoSeleccionado != border)
            {
                border.Background = Brushes.LightGray;
                _TipoSeleccionado = border;
                tipoSeleccionado = border.Tag as Tipo;
            }
            else
            {
                border.Background = Brushes.Transparent;
                _TipoSeleccionado = null;
                tipoSeleccionado = null;
            }

        }

        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
            {
                if (empresaTB.Text == "Empresa")
                {
                    empresaTB.Text = "";
                    empresaTB.Foreground = Brushes.Black;
                }
            }

        private void TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(empresaTB.Text))
            {
                empresaTB.Foreground = Brushes.Gray;
                empresaTB.Text = "Empresa";
            }
        }

        private void TextBoxTipo_GotFocus(object sender, RoutedEventArgs e)
        {
            if (tipoTB.Text == "Tipo")
            {
                tipoTB.Text = "";
                tipoTB.Foreground = Brushes.Black;
            }
        }

        private void TextBoxTipo_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tipoTB.Text))
            {
                tipoTB.Text = "Tipo";
                tipoTB.Foreground = Brushes.Gray;
            }
        }

        private void empresaTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (empresaClearBtn == null) return;
            empresaClearBtn.Visibility = (!string.IsNullOrEmpty(empresaTB.Text) && empresaTB.Text != "Empresa")
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (tipoClearBtn == null) return;
            tipoClearBtn.Visibility = (!string.IsNullOrEmpty(tipoTB.Text) && tipoTB.Text != "Tipo")
                ? Visibility.Visible : Visibility.Collapsed;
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

        private void TextBoxComentario_GotFocus(object sender, RoutedEventArgs e)
        {
            if (comentarioTB.Text == "Comentario")
            {
                comentarioTB.Text = "";
                comentarioTB.Foreground = Brushes.Black;
            }
        }

        private void TextBoxComentario_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(comentarioTB.Text))
            {
                comentarioTB.Text = "Comentario";
                comentarioTB.Foreground = Brushes.Gray;
            }
        }

        private void comentarioTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (comentarioClearBtn == null) return;
            comentarioClearBtn.Visibility = (!string.IsNullOrEmpty(comentarioTB.Text) && comentarioTB.Text != "Comentario")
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
                EmpresaSeleccionada.Background = Brushes.Transparent;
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
                _TipoSeleccionado.Background = Brushes.Transparent;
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

        private void IniciarBtn_Click(object sender, RoutedEventArgs e)
        {

            try
            {
                string abreviatura_empresa = "";
                if (EmpresaSeleccionada != null)
                {
                    if (EmpresaSeleccionada.Child is Grid grid)
                    {
                        if (grid.Children.Count > 0 && grid.Children[0] is TextBlock)
                        {
                            var tb = grid.Children[0] as TextBlock;
                            abreviatura_empresa = tb.Text.ToLower();
                        }
                    }
                }
                else if (EmpresasStackPanel.Children.Count == 1)
                {
                    var border = EmpresasStackPanel.Children[0] as Border;
                    var empresa = border?.Tag as Empresa;
                    if (empresa != null)
                        abreviatura_empresa = empresa.Abreviatura.ToLower();
                    else
                    {
                        var grid = border.Child as Grid;
                        var tb = grid.Children[0] as TextBlock;
                        abreviatura_empresa = tb.Text.ToLower();
                    }
                }
                else
                {
                    foreach (var empresa in Global.EmpresasGlobal)
                    {
                        if (empresaTB.Text.ToLower().Equals(empresa.Abreviatura.ToLower()) || empresaTB.Text.ToLower().Equals(empresa.Nombre.ToLower()))
                        {
                            abreviatura_empresa = empresa.Abreviatura.ToLower();
                        }
                    }
                }
                if (abreviatura_empresa.Equals(""))
                    return;
                Debug.WriteLine("Empresa seleccionada - " + abreviatura_empresa);

                


                string abreviatura_tipo = "";
                if (_TipoSeleccionado != null)
                {
                    if (_TipoSeleccionado.Child is Grid grid)
                    {
                        if (grid.Children.Count > 0 && grid.Children[0] is TextBlock)
                        {
                            var tb = grid.Children[0] as TextBlock;
                            abreviatura_tipo = tb.Text.ToLower();
                        }
                    }
                }
                else if (TiposStackPanel.Children.Count == 1)
                {
                    var border = TiposStackPanel.Children[0] as Border;
                    var tipo = border?.Tag as Tipo;
                    if (tipo != null)
                        abreviatura_tipo = tipo.Abreviatura.ToLower();
                    else
                    {
                        var grid = border.Child as Grid;
                        var tb = grid.Children[0] as TextBlock;
                        abreviatura_tipo = tb.Text.ToLower();
                    }
                }
                else
                {
                    foreach (var tipo in Global.TiposGlobal)
                    {
                        if (tipoTB.Text.ToLower().Equals(tipo.Abreviatura.ToLower()) || tipoTB.Text.ToLower().Equals(tipo.Nombre.ToLower()))
                        {
                            abreviatura_tipo = tipo.Abreviatura.ToLower();
                        }
                    }
                }
                if (abreviatura_tipo.Equals(""))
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

                
                if (gestion.Empresa == null)
                if (gestion.Tipo == null)
                {
                    MessageBox.Show("Tipo no encontrado");
                    return;
                }

                gestion.Tipo = BuscarTipoPorAbreviatura(abreviatura_tipo);
                if (gestion.Tipo == null)
                    return;
                gestion.FechaInicio = DateTime.Now;
                if (comentarioTB.Text.Equals("Comentario"))
                    gestion.Comentario = String.Empty;
                else
                    gestion.Comentario = comentarioTB.Text;
                gestion.Cobrar = CobrarCB.IsChecked.Value;

                _gestionEnCursoWindow = new GestionEnCurso(gestion, Screen.FromPoint(new System.Drawing.Point((int)Global.mainWindow.Left, (int)Global.mainWindow.Top + (int)Global.mainWindow.Height)));
            }
            catch (Exception ex)
            {
                Logger.Error("IniciarBtn_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            FinEvent += FinGestion;
            _gestionEnCursoWindow.Show();

            Global.mainWindow.Visibility = Visibility.Hidden;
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
