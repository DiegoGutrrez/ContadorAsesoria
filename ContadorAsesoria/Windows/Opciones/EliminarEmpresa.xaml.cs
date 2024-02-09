using ContadorAsesoria.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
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
using ContadorAsesoria.Windows.Utils;
using static ContadorAsesoria.Model.Global;

namespace ContadorAsesoria.Windows.Opciones
{
    /// <summary>
    /// Interaction logic for EliminarEmpresa.xaml
    /// </summary>
    public partial class EliminarEmpresa : Window
    {

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private Border? EmpresaSeleccionada = null;


        
        public static MessageBoxResultHandler? MessageBoxSelectedEvent;


        public EliminarEmpresa()
        {
            MessageBoxSelectedEvent += MessageBoxSelected;

            InitializeComponent();

            FillEmpresaStackPanel(Global.EmpresasGlobal);
        }

        public void MessageBoxSelected(MessageBoxResult result)
        {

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
                    //columnas.Add(columna1);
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
            catch (Exception ex)
            {
                Logger.Error("FillEmpresaStackPanel: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al rellenar el panel con las empresas\n " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }

        private void empresaTB_KeyUp(object sender, KeyEventArgs e)
        {
            if (EmpresaSeleccionada != null)
            {
                EmpresaSeleccionada.Background = Brushes.Transparent;
                EmpresaSeleccionada = null;
            }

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


        private void EliminarBtn_Click(object sender, RoutedEventArgs e)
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
                if (abreviatura_empresa.Equals(""))
                    return;
                Debug.WriteLine("Empresa seleccionada - " + abreviatura_empresa);

                Empresa empresa_seleccionada = BuscarEmpresaPorAbreviatura(abreviatura_empresa);


                MessageBoxSiNo msgbox = new MessageBoxSiNo($"¿Está seguro de que desea eliminar esta empresa '{empresa_seleccionada.Abreviatura} - {empresa_seleccionada.Nombre}'?");
                msgbox.SetOwner(this);
                if(msgbox.CustomShowDialog() == MessageBoxResult.Yes)
                {
                    if (!Global.EmpresasGlobal.Remove(empresa_seleccionada))
                    {
                        MessageBox.Show("No se ha podido eliminar la empresa.");
                        return;
                    }

                    Empresa.GuardarEnArchivo(Global.EmpresasGlobal,Global.GlobalConfiguration.ruta_archivo_empresas);

                    Global.EmpresasGlobal = Empresa.CargarEmpresasDesdeArchivo(Global.GlobalConfiguration.ruta_archivo_empresas);

                    FillEmpresaStackPanel(Global.EmpresasGlobal);
                }
                
                /*gestion.Empresa = BuscarEmpresaPorAbreviatura(abreviatura_empresa);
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

                _gestionEnCursoWindow = new GestionEnCurso(gestion);*/
            }
            catch (Exception ex)
            {
                Logger.Error("IniciarBtn_Click: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
    }
}
