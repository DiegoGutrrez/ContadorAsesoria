using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Views.Gestiones;
using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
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
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();



        Gestion _gestion;
        int _numeroGestion;


        List<ColumnDefinition> columnas = new List<ColumnDefinition>();

        private Border? EmpresaSeleccionada = null;

        private Border? _TipoSeleccionado = null;

        private GestionEnCurso _gestionEnCursoWindow;

        public ModificarGestion(Gestion gestion, int numeroGestion)
        {
            _gestion = gestion;
            _numeroGestion = numeroGestion;

            InitializeComponent();

            FillEmpresaStackPanel(Global.EmpresasGlobal);


            FillTiposStackPanel(Global.TiposGlobal);


            empresaTB.Text = gestion.Empresa.Nombre;
            empresaTB_KeyUp(empresaTB,null);
            tipoTB.Text = gestion.Tipo.Nombre;
            tipoTB_KeyUp(tipoTB, null);

            FechaInicioTB.Text = gestion.FechaInicio.ToString("dd/MM/yyyy");
            HoraInicioTB.Text = gestion.FechaInicio.ToString("HH:mm:ss");
            FechaFinTB.Text = gestion.FechaFin.ToString("dd/MM/yyyy");
            HoraFinTB.Text = gestion.FechaFin.ToString("HH:mm:ss");

            if (gestion.Cobrar)
                CobrarCB.IsChecked = true;
            else
                CobrarCB.IsChecked = false;

            comentarioTB.Text = gestion.Comentario;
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
            empresaTB_KeyUp(empresaTB, null);
        }

        private void tipoClearBtn_Click(object sender, RoutedEventArgs e)
        {
            tipoTB.Clear();
            tipoTB.Focus();
            tipoTB_KeyUp(tipoTB, null);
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
            Gestion gestionModificada = new Gestion();
            gestionModificada.Empresa = new Empresa();
            gestionModificada.Tipo = new Tipo();

            gestionModificada.Usuario = _gestion.Usuario;

            string abreviatura_empresa = ObtenerEmpresa();

            string abreviatura_tipo = ObtenerTipo();


            gestionModificada.Empresa = BuscarEmpresaPorAbreviatura(abreviatura_empresa);
            if(gestionModificada.Empresa == null)
            {
                MessageBox.Show("Empresa no encontrada");
                return;
            }

            gestionModificada.Tipo = BuscarTipoPorAbreviatura(abreviatura_tipo);
            if (gestionModificada.Tipo == null)
            {
                MessageBox.Show("Tipo no encontrado");
                return;
            }

            string formato = "dd/MM/yyyy HH:mm:ss";
            try
            {
                string fechaInicio = FechaInicioTB.Text + " " + HoraInicioTB.Text;
                gestionModificada.FechaInicio = DateTime.ParseExact(fechaInicio, formato, CultureInfo.InvariantCulture);

                string fechaFin = FechaFinTB.Text + " " + HoraFinTB.Text;
                gestionModificada.FechaFin = DateTime.ParseExact(fechaFin, formato, CultureInfo.InvariantCulture);
            }
            catch(Exception ex)
            {
                MessageBox.Show("Fecha incorrecta.");
                return;
            }
            TimeSpan diferencia = gestionModificada.FechaFin - gestionModificada.FechaInicio;
            //gestionModificada.TiempoTotal = diferencia.ToString(@"hh\:mm\:ss");
            gestionModificada.TiempoTotal = $"{(int)diferencia.TotalHours:00}:{diferencia.Minutes:00}:{diferencia.Seconds:00}";

            if(comentarioTB.Text.Equals("Comentario"))
                gestionModificada.Comentario = "";
            else
                gestionModificada.Comentario = comentarioTB.Text;
            gestionModificada.Cobrar = CobrarCB.IsChecked.Value;

            Gestiones.GestionModificadaEvent.Invoke(gestionModificada, _numeroGestion);

            this.Close();

            

        }



        private string ObtenerEmpresa()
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
                var grid = border.Child as Grid;
                var tb = grid.Children[0] as TextBlock;

                abreviatura_empresa = tb.Text.ToLower();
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

            Debug.WriteLine("Empresa seleccionada - " + abreviatura_empresa);

            return abreviatura_empresa;
        }

        private string ObtenerTipo()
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

            Debug.WriteLine("Tipo seleccionado - " + abreviatura_tipo);

            return abreviatura_tipo;
        }

        public Empresa BuscarEmpresaPorAbreviatura(string abreviatura)
        {

            foreach (var empresa in Global.EmpresasGlobal)
            {
                if (empresa.Abreviatura.ToLower().Equals(abreviatura.ToLower()))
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

        private void CancelarBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void EliminarBorder_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxSiNo msgbox = new MessageBoxSiNo("¿Está seguro de que desea eliminar esta gestión?");
            msgbox.SetOwner(this);

            if (msgbox.CustomShowDialog() == MessageBoxResult.Yes)
            {
                var res = Gestion.ObtenerGestionesDeArchivoTabuladores(Global.GlobalConfiguration.ruta_archivo_resultados, false);
                
                int i = 0;
                foreach(var tipo in res)
                {
                    if(_gestion.FechaInicio == tipo.FechaInicio && _gestion.FechaFin == _gestion.FechaFin)
                    {
                        break;
                    }
                    i++;
                }

                res.RemoveAt(i);

                Gestion.GuardarEnArchivo(res, Global.GlobalConfiguration.ruta_archivo_resultados);

                this.Close();
            }
        }

        private void EliminarBorder_MouseEnter(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;

            if (border != null)
            {
                border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFC30000"));
                EliminarLabel.Foreground = Brushes.White;
            }

        }

        private void EliminarBorder_MouseLeave(object sender, MouseEventArgs e)
        {
            Border border = sender as Border;

            if (border != null)
            {
                border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF3F3F3"));
                EliminarLabel.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFC30000"));
            }
        }
    }
}
