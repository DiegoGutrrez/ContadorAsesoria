using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static ContadorAsesoria.Model.Global;
using static ContadorAsesoria.Views.Gestiones.Gestiones;

namespace ContadorAsesoria.Windows.Opciones
{
    /// <summary>
    /// Interaction logic for EliminarTipo.xaml
    /// </summary>
    public partial class EliminarTipo : Window
    {
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

        private Border? EmpresaSeleccionada = null;


        private Border? _TipoSeleccionado = null;


        public EliminarTipo()
        {
            InitializeComponent();
            //Topmost = true;
                
            FillTiposStackPanel(Global.TiposGlobal);
        }


        public void SetOwner(Window owner)
        {
            Owner = owner;

            // Centra la ventana secundaria en relación con la ventana principal
            double left = Owner.Left + (this.Owner.Width - Width) / 2;
            double top = Owner.Top + (Owner.Height - Height) / 2;
            Left = left;
            Top = top;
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
                    //columnas.Add(columna1);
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
                    border.Background = Brushes.Transparent;
                    border.MouseDown += Tipo_MouseDown;
                    border.CornerRadius = new CornerRadius(5);

                    // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                    TiposStackPanel.Children.Add(border);

                }
            }
            catch (Exception ex)
            {
                _logger.Error("FillTiposStackPanel" + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al llenar el panel con los tipos.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }


        }


        private void EliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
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
                    var grid = border.Child as Grid;
                    var tb = grid.Children[0] as TextBlock;

                    abreviatura_tipo = tb.Text.ToLower();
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

                Tipo tipo_seleccionado = BuscarTipoPorAbreviatura(abreviatura_tipo);
                
                if (tipo_seleccionado == null)
                    throw new Exception("Se ha producido un error al eliminar el tipo.");

                MessageBoxSiNo msgbox = new MessageBoxSiNo($"¿Está seguro de que desea eliminar este tipo '{tipo_seleccionado.Abreviatura} - {tipo_seleccionado.Nombre}'?");
                msgbox.SetOwner(this);
                if (msgbox.CustomShowDialog() == MessageBoxResult.Yes)
                {
                    if (!Global.TiposGlobal.Remove(tipo_seleccionado))
                    {
                        MessageBox.Show("No se ha podido eliminar el tipo.");
                        _logger.Error($"No se ha podido eliminar el tipo con el Remove() : '{tipo_seleccionado.Abreviatura} - {tipo_seleccionado.Nombre}'");
                        return;
                    }

                    Tipo.GuardarEnArchivo(Global.TiposGlobal, Global.GlobalConfiguration.ruta_archivo_tipos);

                    _TipoSeleccionado = null;

                    MainView.UpdateUIEvent?.Invoke();

                    FillTiposStackPanel(Global.TiposGlobal);
                }

            }
            catch (Exception ex)
            {
                _logger.Error("EliminarBtn_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        private void tipoTB_KeyUp(object sender, KeyEventArgs e)
        {
            if (_TipoSeleccionado != null)
            {
                _TipoSeleccionado.Background = Brushes.Transparent;
                _TipoSeleccionado = null;
            }

            List<Tipo> tiposFiltrado = new List<Tipo>();

            foreach (var tipo in Global.TiposGlobal)
            {
                string abreviatura_nombre = tipo.Abreviatura.ToLower() + " " + tipo.Nombre.ToLower();
                if (abreviatura_nombre.Contains(tipoTB.Text.ToLower()))
                {
                    tiposFiltrado.Add(tipo);
                }
            }

            FillTiposStackPanel(tiposFiltrado);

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
            }
            else
            {
                border.Background = Brushes.Transparent;
                _TipoSeleccionado = null;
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

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (tipoClearBtn == null) return;
            tipoClearBtn.Visibility = (!string.IsNullOrEmpty(tipoTB.Text) && tipoTB.Text != "Tipo")
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void tipoClearBtn_Click(object sender, RoutedEventArgs e)
        {
            tipoTB.Clear();
            tipoTB.Focus();
            tipoTB_KeyUp(tipoTB, null);
        }


    }
}
