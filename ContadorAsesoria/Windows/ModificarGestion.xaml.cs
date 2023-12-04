using ContadorAsesoria.Model;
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

namespace ContadorAsesoria.Windows
{
    /// <summary>
    /// Interaction logic for ModificarGestion.xaml
    /// </summary>
    public partial class ModificarGestion : Window
    {

        Gestion _gestion;

        List<ColumnDefinition> columnas = new List<ColumnDefinition>();

        private Border? EmpresaSeleccionada = null;

        private Border? _TipoSeleccionado = null;

        private GestionEnCurso _gestionEnCursoWindow;

        public ModificarGestion(Gestion gestion)
        {
            _gestion = gestion;
            InitializeComponent();

            FillEmpresaStackPanel(Global.EmpresasGlobal);


            FillTiposStackPanel(Global.TiposGlobal);
        }

        public void FillEmpresaStackPanel(List<Empresa> empresas)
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
                border.Background = Brushes.Transparent;
                border.MouseDown += Empresa_MouseDown;
                border.CornerRadius = new CornerRadius(5);

                // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                EmpresasStackPanel.Children.Add(border);

            }
        }

        public void FillTiposStackPanel(List<Tipo> tipos)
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
                border.Background = Brushes.Transparent;
                border.MouseDown += Tipo_MouseDown;
                border.CornerRadius = new CornerRadius(5);

                // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                TiposStackPanel.Children.Add(border);

            }
        }


        private void Empresa_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;

            if (EmpresaSeleccionada != null)
            {
                EmpresaSeleccionada.Background = Brushes.Transparent;
            }



            if (border.Background == Brushes.Transparent && EmpresaSeleccionada != border)
            {
                border.Background = Brushes.LightGray;
                EmpresaSeleccionada = border;
            }
            else
            {
                border.Background = Brushes.Transparent;
                EmpresaSeleccionada = null;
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
            }
            else
            {
                border.Background = Brushes.Transparent;
                _TipoSeleccionado = null;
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
            if (EmpresaSeleccionada != null)
            {
                EmpresaSeleccionada.Background = Brushes.Transparent;
                EmpresaSeleccionada = null;
            }

            //Debug.WriteLine(empresaTB.Text);

            List<Empresa> empresasFiltrado = new List<Empresa>();

            foreach (var empresa in Global.EmpresasGlobal)
            {
                string abreviatura_nombre = empresa.Abreviatura.ToLower() + " " + empresa.Nombre.ToLower();
                if (abreviatura_nombre.Contains(empresaTB.Text.ToLower()))
                {
                    empresasFiltrado.Add(empresa);
                }
            }

            FillEmpresaStackPanel(empresasFiltrado);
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

        private void GuardarBtn_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}
