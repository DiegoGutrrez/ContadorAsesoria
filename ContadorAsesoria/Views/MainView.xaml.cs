using ContadorAsesoria.Windows.Utils;
using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace ContadorAsesoria.Views
{
    /// <summary>
    /// Inicio: se elige empresa y tipo y se inicia una gestión. Las recientes sirven para rellenar los datos.
    /// </summary>
    public partial class MainView : System.Windows.Controls.UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private sealed record Reciente(Gestion Gestion, string Fecha, string Tiempo, string Cobrar);

        public delegate void FinHandler(Gestion? g);
        public static FinHandler? FinEvent;

        public delegate void UpdateUIHandler();
        public static UpdateUIHandler? UpdateUIEvent;

        /// <summary>El ancho que tenía la ventana antes de ensancharla, para volver a él al reducir la interfaz.</summary>
        private double _anchoElegido;

        /// <summary>El que se le ha puesto. Si ya no es ese, lo ha cambiado el usuario.</summary>
        private double _anchoPuesto;

        /// <summary>Lo mismo con el alto.</summary>
        private double _altoElegido;
        private double _altoPuesto;

        /// <summary>Ocho filas.</summary>
        private const double AltoMinimoListas = 320;

        private bool _ajustando;

        public MainView()
        {
            InitializeComponent();

            UpdateUIEvent += ReloadEmpresasTipos;
            IsVisibleChanged += MainView_IsVisibleChanged;
            Loaded += (_, _) => RefrescarRecientesYAjustar();

            ReloadEmpresasTipos();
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
                GuardarGestion(g);

            // Al hacerse visible, la vista vuelve a leer las gestiones recientes.
            Global.mainWindow.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// Guarda una gestión terminada. Si el archivo no se puede escribir (por ejemplo, porque está
        /// abierto en Excel) permite reintentar y, en último caso, la deja en un archivo de rescate.
        /// </summary>
        public static void GuardarGestion(Gestion g)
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
                    if (!Mensaje.Reintentar("No se ha podido guardar la gestión", ex, "Guardarla aparte"))
                        break;
                }
            }

            string rescate = System.IO.Path.Combine(Archivos.CarpetaLocal, "gestiones_sin_guardar.txt");
            System.IO.Directory.CreateDirectory(Archivos.CarpetaLocal);
            System.IO.File.AppendAllText(rescate, g.ALinea() + Environment.NewLine);
            Mensaje.Mostrar("La gestión se ha guardado aparte",
                "No está en el archivo de resultados. Cuando pueda, copie la línea desde este archivo:", ruta: rescate);
        }

        public void ReloadEmpresasTipos()
        {
            DataStore.Instance.Refresh();
            EmpresasListBox.Cargar(DataStore.Instance.Empresas);
            TiposListBox.Cargar(DataStore.Instance.Tipos);
        }

        // ------------------------------------------------------------
        //  Elegir empresa y tipo
        // ------------------------------------------------------------

        private void empresaTB_TextChanged(object sender, TextChangedEventArgs e) =>
            EmpresasListBox.Buscar(empresaTB.Text, conservar: false);

        private void tipoTB_TextChanged(object sender, TextChangedEventArgs e) =>
            TiposListBox.Buscar(tipoTB.Text, conservar: false);

        private void empresaTB_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && EmpresasListBox.ElegirPrimero())
                tipoTB.Focus();
        }

        private void tipoTB_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && TiposListBox.ElegirPrimero())
                IniciarBtn.Focus();
        }

        private void Catalogo_ElegidoCambiado(object? sender, EventArgs e)
        {
            var (empresa, tipo) = (EmpresasListBox.Elegido, TiposListBox.Elegido);
            EmpresaElegidaText.Text = empresa?.Nombre ?? "Elija una empresa";
            TipoElegidoText.Text = tipo?.Nombre ?? "Elija un tipo";
            IniciarBtn.IsEnabled = empresa != null && tipo != null;
        }

        private void CobrarCB_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                CobrarCB.IsChecked = !CobrarCB.IsChecked;
        }

        /// <summary>
        /// Pone el comentario, Cobrar e Iniciar en su propia fila, debajo de empresa y tipo, o al lado, en la
        /// tercera columna. Debajo no se repiten la empresa y el tipo elegidos, para que ocupe poco.
        /// </summary>
        private void ColocarDatos(bool debajo)
        {
            if (debajo == (DatosBorder.Parent == ContenidoPanel))
                return;

            ((Panel)DatosBorder.Parent).Children.Remove(DatosBorder);
            if (debajo)
                ContenidoPanel.Children.Insert(ContenidoPanel.Children.IndexOf(ColumnasPanel) + 1, DatosBorder);
            else
                ColumnasPanel.Children.Add(DatosBorder);

            ElegidosPanel.Visibility = debajo ? Visibility.Collapsed : Visibility.Visible;
            ComentarioText.Margin = new Thickness(0, debajo ? 0 : 8, 0, 0);
            DatosBorder.Margin = new Thickness(0, debajo ? 20 : 0, 0, 0);
            DatosBorder.MinHeight = debajo ? 0 : 404;

            // En su propia fila, Cobrar queda a la altura del campo y el botón, centrado en el alto del recuadro.
            CobrarCB.Height = debajo ? 46 : double.NaN;
            CobrarCB.Margin = new Thickness(0, debajo ? 0 : 8, 0, 0);
            ((Panel)IniciarBtn.Parent).Children.Remove(IniciarBtn);
            (debajo ? (Panel)AccionesPanel : DatosGrid).Children.Add(IniciarBtn);
            IniciarBtn.MinWidth = debajo ? 240 : 0;
            IniciarBtn.Margin = debajo ? new Thickness(0, 0, 0, 6) : new Thickness(0, 8, 0, 0);
        }

        // ------------------------------------------------------------
        //  Gestiones recientes
        // ------------------------------------------------------------

        private void RefrescarRecientesYAjustar()
        {
            ColocarDatos(debajo: Global.GlobalConfiguration.inicio_en_tres_filas);

            List<Gestion> recientes;
            try
            {
                recientes = Gestion.LeerRecientes(Global.GlobalConfiguration.ruta_archivo_resultados, Global.GlobalConfiguration.gestiones_recientes);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudieron leer las gestiones recientes.");
                recientes = new List<Gestion>();
            }

            MostrarRecientes(recientes);

            // Medir ya el layout real antes de calcular, sin depender del turno del dispatcher.
            UpdateLayout();
            AjustarVentana();
        }

        private void MostrarRecientes(List<Gestion> recientes)
        {
            GestionesRecientesStackPanel.Children.Clear();
            foreach (var g in recientes)
            {
                var fila = new System.Windows.Controls.Button
                {
                    Style = (Style)Resources["RecienteStyle"],
                    Content = new Reciente(g, Formato.DiaCercanoYHora(g.FechaInicio, DateTime.Now),
                        Formato.Tiempo(g.TiempoTotal), g.Cobrar ? "Cobrar" : "No cobrar")
                };
                AutomationProperties.SetName(fila, $"Rellenar con los datos de {g.Empresa.Nombre}, {g.Tipo.Nombre}");
                GestionesRecientesStackPanel.Children.Add(fila);
            }

            RecientesBorder.Visibility = recientes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Reciente_DobleClic(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                RellenarCon(((Reciente)((ContentControl)sender).Content).Gestion);
        }

        private void Reciente_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || e.IsRepeat)
                return;

            e.Handled = true;
            RellenarCon(((Reciente)((ContentControl)sender).Content).Gestion);
        }

        /// <summary>
        /// Rellena los campos como en esa gestión, sin iniciarla. Si su empresa o su tipo ya no están en el
        /// catálogo, ese queda sin elegir.
        /// </summary>
        private void RellenarCon(Gestion gestion)
        {
            empresaTB.Clear();
            tipoTB.Clear();
            EmpresasListBox.Elegido = EmpresasListBox.PorNombre(gestion.Empresa.Nombre);
            TiposListBox.Elegido = TiposListBox.PorNombre(gestion.Tipo.Nombre);
            comentarioTB.Text = gestion.Comentario;
            CobrarCB.IsChecked = gestion.Cobrar;
            PageScrollViewer.ScrollToTop();
        }

        /// <summary>
        /// Ensancha la ventana si empresa, tipo y los datos no caben en una fila, y le da al menos el alto de lo que
        /// muestra la vista, sin pasar del tamaño de la pantalla. Si es más alta, lo que sobra es para las listas.
        /// </summary>
        internal void AjustarVentana()
        {
            if (_ajustando)
                return;

            _ajustando = true;
            try
            {
                var ventana = Global.mainWindow;
                if (ventana == null || ventana.RecuperandoVentana || ventana.WindowState != WindowState.Normal || ActualHeight == 0)
                    return;

                Rect zona = Pantalla.ZonaDeTrabajo(ventana);
                bool estabaDentro = zona.Contains(new Point(ventana.Left, ventana.Top));

                // El alto mínimo es con las listas sin estirar y sin la barra, que quita ancho y no va a hacer falta.
                PageScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
                EmpresasListBox.Height = TiposListBox.Height = AltoMinimoListas;
                UpdateLayout();

                if (Math.Abs(ventana.ActualWidth - _anchoPuesto) > 1)
                    _anchoElegido = ventana.ActualWidth;
                if (Math.Abs(ventana.ActualHeight - _altoPuesto) > 1)
                    _altoElegido = ventana.ActualHeight;

                // A lo que piden las columnas se le suma lo que la ventana tiene además: bordes y márgenes.
                double demas = ventana.ActualWidth - ColumnasPanel.ActualWidth * Zoom.Escala;
                double ancho = _anchoElegido;
                if (ancho < demas + ColumnasPanel.AnchoMinimoEnUnaLinea * Zoom.Escala)
                    ancho = Math.Max(ancho, Math.Min(Math.Ceiling(demas + ColumnasPanel.AnchoEnUnaLinea * Zoom.Escala), zona.Width));
                bool cambia = Math.Abs(ventana.ActualWidth - ancho) > 1;
                if (cambia)
                {
                    ventana.Width = _anchoPuesto = ancho;
                    UpdateLayout();
                }

                double minimo = Math.Ceiling((ContenidoPanel.DesiredSize.Height - ActualHeight) * Zoom.Escala + ventana.ActualHeight);
                double alto = Math.Max(_altoElegido, Math.Min(minimo, zona.Height - 40));
                Logger.Info($"AjustarVentana: contenido={ContenidoPanel.DesiredSize.Height:F0} ventana={ancho:F0}x{alto:F0}");
                if (Math.Abs(ventana.ActualHeight - alto) > 1)
                {
                    ventana.Height = _altoPuesto = alto;
                    cambia = true;
                }

                // Al crecer no puede quedar fuera de la pantalla el botón de iniciar.
                if (cambia && estabaDentro)
                {
                    ventana.Left = Math.Max(zona.Left, Math.Min(ventana.Left, zona.Right - ancho));
                    ventana.Top = Math.Max(zona.Top, Math.Min(ventana.Top, zona.Bottom - alto));
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "AjustarVentana");
            }
            finally
            {
                PageScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                UpdateLayout();
                _ajustando = false;
                AjustarListas();
            }
        }

        private void Contenido_SizeChanged(object sender, SizeChangedEventArgs e) => AjustarListas();

        /// <summary>Alarga las listas de empresas y tipos hasta ocupar el alto que sobra en la ventana.</summary>
        private void AjustarListas()
        {
            if (_ajustando || ActualHeight == 0)
                return;

            // En una ventana muy estrecha están una debajo de otra y se reparten lo que sobra.
            bool juntas = Math.Abs(EmpresasListBox.TranslatePoint(default, ContenidoPanel).Y - TiposListBox.TranslatePoint(default, ContenidoPanel).Y) < 1;
            double sobra = (ActualHeight - ContenidoPanel.DesiredSize.Height) / (juntas ? 1 : 2);
            double alto = Math.Max(AltoMinimoListas, Math.Floor(EmpresasListBox.Height + sobra));
            if (alto != EmpresasListBox.Height)
                EmpresasListBox.Height = TiposListBox.Height = alto;
        }

        // ------------------------------------------------------------
        //  Gestión en curso
        // ------------------------------------------------------------

        private void IniciarBtn_Click(object sender, RoutedEventArgs e) => IniciarGestion();

        private void IniciarGestion()
        {
            // Con la ventana ya oculta hay una en curso: un clic o un Intro de más no abren otra.
            if (!Global.mainWindow.IsVisible
                || EmpresasListBox.Elegido is not Empresa empresa || TiposListBox.Elegido is not Tipo tipo)
            {
                return;
            }

            try
            {
                AbrirGestionEnCurso(GestionPendiente.Crear(new Gestion
                {
                    Usuario = Global.GlobalConfiguration.usuario,
                    Empresa = empresa,
                    Tipo = tipo,
                    FechaInicio = DateTime.Now,
                    Comentario = string.IsNullOrWhiteSpace(comentarioTB.Text) ? string.Empty : comentarioTB.Text,
                    Cobrar = CobrarCB.IsChecked == true
                }));
            }
            catch (Exception ex)
            {
                Logger.Error("IniciarGestion: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido iniciar la gestión", ex);
            }
        }

        private void AbrirGestionEnCurso(GestionPendiente pendiente)
        {
            var ventana = new GestionEnCurso(pendiente, System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)Global.mainWindow.Left, (int)Global.mainWindow.Top + (int)Global.mainWindow.Height)));

            // Asignación, no "+=": una suscripción repetida guardaría la gestión dos veces.
            FinEvent = FinGestion;
            ventana.Show();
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
            GuardarGestion(pendiente.Terminar());
            pendiente.Borrar();
            RefrescarRecientesYAjustar();
        }
    }
}
