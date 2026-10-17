using ContadorAsesoria.Model;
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

namespace ContadorAsesoria.Views.Gestiones
{
    /// <summary>
    /// Interaction logic for ModificarGestionView.xaml
    /// </summary>
    public partial class ModificarGestionView : UserControl
    {
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();



        Gestion _gestion;
        int _numeroGestion;


        List<ColumnDefinition> columnas = new List<ColumnDefinition>();

        private Border? EmpresaSeleccionada = null;

        private Border? _TipoSeleccionado = null;

        private static readonly SolidColorBrush SelectionBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0xF1, 0xFC));
        private static readonly SolidColorBrush AccentBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x6E, 0xBE));
        private static readonly SolidColorBrush PillBrush = new SolidColorBrush(Color.FromRgb(0xEE, 0xF2, 0xF7));
        private static readonly SolidColorBrush HoverBrush = new SolidColorBrush(Color.FromRgb(0xF1, 0xF5, 0xFB));

        public ModificarGestionView(Gestion gestion, int numeroGestion)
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

            ActualizarGuardarBtn();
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
                border.CornerRadius = new CornerRadius(8);
                border.Padding = new Thickness(6, 4, 6, 4);
                border.Margin = new Thickness(0, 2, 0, 2);

                // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                EmpresasStackPanel.Children.Add(border);

            }

            ActualizarGuardarBtn();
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
                border.CornerRadius = new CornerRadius(8);
                border.Padding = new Thickness(6, 4, 6, 4);
                border.Margin = new Thickness(0, 2, 0, 2);

                // Agregar el Border redondeado a tu contenedor principal (por ejemplo, un StackPanel o un Window)
                TiposStackPanel.Children.Add(border);

            }

            ActualizarGuardarBtn();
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
            }
            else
            {
                if (EmpresaSeleccionada != null)
                    MarcarBordeSeleccionado(EmpresaSeleccionada, false);
                MarcarBordeSeleccionado(border, true);
                EmpresaSeleccionada = border;
            }

            ActualizarGuardarBtn();
        }

        private void Tipo_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            if (border == null) return;

            if (_TipoSeleccionado == border)
            {
                MarcarBordeSeleccionado(border, false);
                _TipoSeleccionado = null;
            }
            else
            {
                if (_TipoSeleccionado != null)
                    MarcarBordeSeleccionado(_TipoSeleccionado, false);
                MarcarBordeSeleccionado(border, true);
                _TipoSeleccionado = border;
            }

            ActualizarGuardarBtn();
        }

        private void empresaTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (empresaClearBtn == null) return;
            empresaClearBtn.Visibility = !string.IsNullOrEmpty(empresaTB.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            ActualizarGuardarBtn();
        }

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (tipoClearBtn == null) return;
            tipoClearBtn.Visibility = !string.IsNullOrEmpty(tipoTB.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            ActualizarGuardarBtn();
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
            if (EmpresaSeleccionada != null)
            {
                MarcarBordeSeleccionado(EmpresaSeleccionada, false);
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
                MarcarBordeSeleccionado(_TipoSeleccionado, false);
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

        /// <summary>
        /// Habilita "Guardar" solo cuando hay una empresa y un tipo resueltos
        /// (seleccionados en la lista, o escritos y coincidentes con uno existente).
        /// </summary>
        private void ActualizarGuardarBtn()
        {
            if (GuardarBtn == null) return;

            GuardarBtn.IsEnabled =
                !string.IsNullOrEmpty(ObtenerEmpresa()) &&
                !string.IsNullOrEmpty(ObtenerTipo());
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

            if (string.IsNullOrWhiteSpace(comentarioTB.Text))
                gestionModificada.Comentario = "";
            else
                gestionModificada.Comentario = comentarioTB.Text;
            gestionModificada.Cobrar = CobrarCB.IsChecked.Value;

            Gestiones.GestionModificadaEvent.Invoke(gestionModificada, _numeroGestion);

            Global.mainWindow.VolverAGestiones(recargar: true);

            

        }



        private string ObtenerEmpresa()
        {
            string abreviatura_empresa = "";
            if (EmpresaSeleccionada != null)
            {
                if (EmpresaSeleccionada.Tag is Empresa empSel)
                    abreviatura_empresa = empSel.Abreviatura.ToLower();
            }
            else if (EmpresasStackPanel.Children.Count == 1)
            {
                var border = EmpresasStackPanel.Children[0] as Border;
                var empresa = border?.Tag as Empresa;
                if (empresa != null)
                    abreviatura_empresa = empresa.Abreviatura.ToLower();
                else if (border?.Child is Grid grid
                    && grid.Children.Count > 0 && grid.Children[0] is Border pill
                    && pill.Child is TextBlock tb)
                {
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

            Debug.WriteLine("Empresa seleccionada - " + abreviatura_empresa);

            return abreviatura_empresa;
        }

        private string ObtenerTipo()
        {
            string abreviatura_tipo = "";
            if (_TipoSeleccionado != null)
            {
                if (_TipoSeleccionado.Tag is Tipo tipoSel)
                    abreviatura_tipo = tipoSel.Abreviatura.ToLower();
            }
            else if (TiposStackPanel.Children.Count == 1)
            {
                var border = TiposStackPanel.Children[0] as Border;
                var tipo = border?.Tag as Tipo;
                if (tipo != null)
                    abreviatura_tipo = tipo.Abreviatura.ToLower();
                else if (border?.Child is Grid grid
                    && grid.Children.Count > 0 && grid.Children[0] is Border pill
                    && pill.Child is TextBlock tb)
                {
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

        private void VolverBtn_Click(object sender, RoutedEventArgs e)
        {
            Global.mainWindow.VolverAGestiones(recargar: true);
        }

        private void CancelarBtn_Click(object sender, RoutedEventArgs e)
        {
            Global.mainWindow.VolverAGestiones(recargar: true);
        }

        private void EliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxSiNo msgbox = new MessageBoxSiNo("¿Está seguro de que desea eliminar esta gestión?");
            msgbox.SetOwner(Global.mainWindow);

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

                Global.mainWindow.VolverAGestiones(recargar: true);
            }
        }
    }
}
