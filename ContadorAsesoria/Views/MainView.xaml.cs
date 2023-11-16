using ContadorAsesoria.Model;
using ContadorAsesoria.Tests;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ContadorAsesoria.Views
{
    /// <summary>
    /// Interaction logic for MainView.xaml
    /// </summary>
    public partial class MainView : UserControl
    {

        List<ColumnDefinition> columnas = new List<ColumnDefinition>();

        private Border? EmpresaSeleccionada = null;

        private Border? _TipoSeleccionado = null;

        private GestionEnCurso _gestionEnCursoWindow;


        List<Tipo> TiposGlobal = new List<Tipo>
            {
                new Tipo { Abreviatura = "110", Nombre = "110" },
                new Tipo { Abreviatura = "F", Nombre = "Fiscal" },
                new Tipo { Abreviatura = "C", Nombre = "Contable" },
                new Tipo { Abreviatura = "A", Nombre = "Asesoramiento" },
                new Tipo { Abreviatura = "303", Nombre = "303" },
                new Tipo { Abreviatura = "P1", Nombre = "Prueba 1" },
                new Tipo { Abreviatura = "P12", Nombre = "Prueba 2" },
                new Tipo { Abreviatura = "P3", Nombre = "Prueba 3" },
                new Tipo { Abreviatura = "P4", Nombre = "Prueba 4" },
                // Agrega más elementos según sea necesario
            };

        public delegate void FinHandler(Gestion g);
        public static FinHandler FinEvent;

        public MainView()
        {
            InitializeComponent();

            FinEvent += FinGestion;

            FillEmpresaStackPanel(Global.EmpresasGlobal);


            FillTiposStackPanel(TiposGlobal);
        }

        public void FinGestion(Gestion g)
        {
            _gestionEnCursoWindow.Close();
            g.GuardarEnArchivo(Global.GlobalConfiguration.ruta_archivo_resultados);
            Debug.WriteLine("AAAAA");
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

            if(EmpresaSeleccionada != null)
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
            if(EmpresaSeleccionada != null)
            {
                EmpresaSeleccionada.Background = Brushes.Transparent;
                EmpresaSeleccionada = null;
            }
            
            //Debug.WriteLine(empresaTB.Text);

            List<Empresa> empresasFiltrado = new List<Empresa>();

            foreach(var empresa in Global.EmpresasGlobal)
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
            if(_TipoSeleccionado != null)
            {
                _TipoSeleccionado.Background = Brushes.Transparent;
                _TipoSeleccionado = null;
            }

            List<Tipo> tiposFiltrado = new List<Tipo>();

            foreach (var tipo in TiposGlobal)
            {
                string abreviatura_nombre = tipo.Abreviatura.ToLower() + " " + tipo.Nombre.ToLower();
                if (abreviatura_nombre.Contains(tipoTB.Text.ToLower()))
                {
                    tiposFiltrado.Add(tipo);
                }
            }

            FillTiposStackPanel(tiposFiltrado);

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
            else if(EmpresasStackPanel.Children.Count == 1)
            {
                var border = EmpresasStackPanel.Children[0] as Border;
                var grid = border.Child as Grid;
                var tb = grid.Children[0] as TextBlock;

                abreviatura_empresa = tb.Text.ToLower();
            }
            else
            {
                foreach(var empresa in Global.EmpresasGlobal)
                {
                    if (empresaTB.Text.ToLower().Equals(empresa.Abreviatura.ToLower()) || empresaTB.Text.ToLower().Equals(empresa.Nombre.ToLower()))
                    {
                        abreviatura_empresa = empresa.Abreviatura.ToLower();
                    }
                }
            }

            Debug.WriteLine("Empresa seleccionada - "+ abreviatura_empresa);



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
                foreach (var tipo in TiposGlobal)
                {
                    if (tipoTB.Text.ToLower().Equals(tipo.Abreviatura.ToLower()) || tipoTB.Text.ToLower().Equals(tipo.Nombre.ToLower()))
                    {
                        abreviatura_tipo = tipo.Abreviatura.ToLower();
                    }
                }
            }

            Debug.WriteLine("Tipo seleccionado - " + abreviatura_tipo);

            Gestion gestion = new Gestion();
            gestion.Empresa = BuscarEmpresaPorAbreviatura(abreviatura_empresa);
            gestion.Tipo = BuscarTipoPorAbreviatura(abreviatura_tipo);
            gestion.FechaInicio = DateTime.Now;
            gestion.Comentario = comentarioTB.Text;
            gestion.Cobrar = CobrarCB.IsChecked.Value;

            _gestionEnCursoWindow = new GestionEnCurso(gestion);

            _gestionEnCursoWindow.Show();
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

            foreach (var tipo in TiposGlobal)
            {
                if (tipo.Abreviatura.ToLower().Equals(abreviatura.ToLower()))
                    return tipo;
            }

            return null;
        }

    }
}
