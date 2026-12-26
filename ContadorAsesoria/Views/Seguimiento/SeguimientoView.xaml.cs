using ContadorAsesoria.Windows.Utils;
using ContadorAsesoria.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ContadorAsesoria.Views.Seguimiento
{
    /// <summary>
    /// Las gestiones de cada día sobre una regla horaria. Se ven, se modifican y se eliminan; para crearlas
    /// están Inicio y Gestiones.
    /// </summary>
    public partial class SeguimientoView : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>Tiempo total y Cobrar, a la derecha de la regla.</summary>
        private const double AnchoFinal = 70 + 92;

        /// <summary>Reloj. Se sustituye en las pruebas.</summary>
        public static Func<DateTime> Ahora { get; set; } = () => DateTime.Now;

        private List<Gestion> _gestiones = new();
        private DiasConGestiones _dias = new(Array.Empty<Gestion>(), Ahora());
        private DateTime _dia;
        private List<Gestion> _delDia = new();
        private string? _rutaCargada;
        private DateTime _fechaCargadaUtc;

        /// <summary>Fila abierta y su editor. Solo puede haber una.</summary>
        private FilaSeguimiento? _abierta;
        private EditorGestion? _editor;

        public SeguimientoView()
        {
            InitializeComponent();
            _dia = _dias.Hoy;

            // Mueve la línea de la hora actual.
            var minutero = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            minutero.Tick += (_, _) => Dibujar();
            IsVisibleChanged += async (_, e) =>
            {
                minutero.IsEnabled = e.NewValue is true;
                if (e.NewValue is true)
                    await CargarAsync();
            };
        }

        // ------------------------------------------------------------
        //  Datos
        // ------------------------------------------------------------

        /// <summary>Lee el archivo si ha cambiado. Con cambios a medias no se toca nada.</summary>
        private async Task CargarAsync()
        {
            if (_editor?.HayCambios == true)
                return;

            try
            {
                string ruta = Global.GlobalConfiguration.ruta_archivo_resultados;
                DateTime fecha = File.Exists(ruta) ? File.GetLastWriteTimeUtc(ruta) : DateTime.MinValue;
                bool primera = _rutaCargada == null;
                if (ruta != _rutaCargada || fecha != _fechaCargadaUtc)
                {
                    var gestiones = await Task.Run(() => Gestion.Leer(ruta, out _));
                    _gestiones = gestiones;
                    _rutaCargada = ruta;
                    _fechaCargadaUtc = fecha;
                }

                // Aunque el archivo sea el mismo, puede haber cambiado el día.
                _dias = new DiasConGestiones(_gestiones, Ahora());
                MostrarDia(primera || !_dias.Semana(_dia).Contains(_dia) ? _dias.Hoy : _dia);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudieron cargar las gestiones en Seguimiento.");
                if (Mensaje.Reintentar("No se han podido leer las gestiones", ex, "Cerrar"))
                    await CargarAsync();
            }
        }

        // ------------------------------------------------------------
        //  Días
        // ------------------------------------------------------------

        /// <summary>Con cambios sin guardar no se sale de la gestión: se avisa en su editor.</summary>
        private bool PuedeSalir()
        {
            if (_editor?.HayCambios != true)
                return true;

            _editor.AvisarDeCambios();
            return false;
        }

        private void IrA(DateTime dia)
        {
            if (!PuedeSalir())
                return;

            MostrarDia(dia);
            PageScrollViewer.ScrollToTop();
        }

        private void Hoy_Click(object sender, RoutedEventArgs e) => IrA(_dias.Hoy);

        private void Anterior_Click(object sender, RoutedEventArgs e) => IrA(_dias.SemanaAnterior(_dia));

        private void Siguiente_Click(object sender, RoutedEventArgs e) => IrA(_dias.SemanaSiguiente(_dia) ?? _dias.Hoy);

        private void MostrarDia(DateTime dia)
        {
            _dia = dia;
            _delDia = _dias.Del(dia);
            _abierta = null;
            _editor = null;

            TituloText.Text = Formato.DiaLargo(dia, Ahora());
            HoyBtn.IsEnabled = dia != _dias.Hoy;
            SiguienteBtn.IsEnabled = _dias.SemanaSiguiente(dia) != null;
            CrearBotonesDeDias();

            FilasPanel.Children.Clear();
            foreach (var gestion in _delDia)
            {
                var fila = new FilaSeguimiento(gestion);
                fila.Pulsada += (_, _) => AbrirOCerrar(fila);
                FilasPanel.Children.Add(fila);
            }
            VacioPanel.Visibility = _delDia.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Dibujar();
        }

        private void CrearBotonesDeDias()
        {
            var español = CultureInfo.GetCultureInfo("es-ES");
            DiasPanel.Children.Clear();
            foreach (DateTime dia in _dias.Semana(_dia))
            {
                string nombre = dia.ToString("ddd", español).TrimEnd('.');
                var textos = new StackPanel();
                textos.Children.Add(new TextBlock { Text = char.ToUpper(nombre[0], español) + nombre[1..], FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center });
                textos.Children.Add(new TextBlock { Text = dia.Day.ToString(), FontSize = 20, FontWeight = FontWeights.ExtraBold, Margin = new Thickness(0, -2, 0, 0), HorizontalAlignment = HorizontalAlignment.Center });

                bool elegido = dia == _dia, sePuede = _dias.SePuedeAbrir(dia);
                var boton = new Button
                {
                    Content = textos,
                    Style = (Style)FindResource(elegido ? "PrimaryButtonStyle" : "PlanoButtonStyle"),
                    FontWeight = elegido ? FontWeights.Bold : FontWeights.Normal,
                    Width = 58,
                    Height = 54,
                    Padding = new Thickness(0),
                    Margin = new Thickness(DiasPanel.Children.Count == 0 ? 4 : 0, 0, 4, 0),
                    IsEnabled = sePuede,
                    Opacity = sePuede ? 1 : 0.75
                };
                AutomationProperties.SetName(boton, Formato.DiaLargo(dia, Ahora()));
                boton.Click += (_, _) => IrA(dia);
                DiasPanel.Children.Add(boton);
            }
        }

        // ------------------------------------------------------------
        //  Editor
        // ------------------------------------------------------------

        private void AbrirOCerrar(FilaSeguimiento fila)
        {
            if (!PuedeSalir())
                return;

            bool cerrar = fila == _abierta;
            CerrarEditor();
            if (cerrar)
                return;

            _abierta = fila;
            // Ocupa todo el ancho de la ventana, por encima del margen de la página.
            _editor = new EditorGestion(fila.Gestion) { Margin = new Thickness(-32, 0, -32, 0) };
            _editor.Cambiado += (_, _) =>
            {
                _abierta!.Mostrar(_editor.Borrador());
                Dibujar();
            };
            _editor.Terminado += Editor_Terminado;
            FilasPanel.Children.Insert(FilasPanel.Children.IndexOf(fila) + 1, _editor);
            _editor.Loaded += (sender, _) => ((FrameworkElement)sender).BringIntoView();
        }

        private async void Editor_Terminado(object? sender, bool cambiado)
        {
            CerrarEditor();
            if (cambiado)
                await CargarAsync();
        }

        private void CerrarEditor()
        {
            if (_abierta == null)
                return;

            FilasPanel.Children.Remove(_editor);
            _abierta.Mostrar(_abierta.Gestion);
            _abierta = null;
            _editor = null;
            Dibujar();
        }

        // ------------------------------------------------------------
        //  Regla del día
        // ------------------------------------------------------------

        private void TablaGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.WidthChanged)
                Dibujar();
        }

        private void Dibujar()
        {
            double anchoTotal = TablaGrid.ActualWidth;
            if (anchoTotal <= AnchoFinal)
                return;

            double anchoNombre = Math.Clamp(anchoTotal * 0.22, 150, 264);
            double ancho = Math.Max(0, anchoTotal - anchoNombre - AnchoFinal);

            // Mientras se arrastra, la fila abierta va con el borrador.
            var gestiones = _delDia.Select(g => g == _abierta?.Gestion ? _editor!.Borrador() : g).ToList();
            var escala = DiasConGestiones.Escala(_dia, gestiones);
            DateTime ahora = Ahora();
            double? lineaAhora = ahora.Date == _dia && escala.Contiene(ahora) ? escala.Posicion(ahora) * ancho : null;

            // Si no cabe al lado de las horas, encima.
            Grid.SetRow(LeyendaPanel, anchoNombre < 230 ? 0 : 1);
            HorasCanvas.Margin = LineasCanvas.Margin = new Thickness(anchoNombre, 0, 0, 0);
            HorasCanvas.Children.Clear();
            LineasCanvas.Children.Clear();
            foreach (DateTime marca in escala.Marcas(ancho, separacionMinima: 28))
            {
                double x = escala.Posicion(marca) * ancho;
                Linea(x, 1, "LineaSuaveBrush");
                var hora = new TextBlock
                {
                    Text = marca.Date > _dia ? "24" : marca.Hour.ToString(), FontSize = 14, Width = 30, TextAlignment = TextAlignment.Center,
                    Foreground = (Brush)FindResource("MutedBrush")
                };
                Canvas.SetLeft(hora, x - 15);
                HorasCanvas.Children.Add(hora);
            }
            if (lineaAhora is double posicion)
                Linea(posicion, 2, "TextBrush");

            foreach (var (fila, gestion) in FilasPanel.Children.OfType<FilaSeguimiento>().Zip(gestiones))
                fila.Dibujar(gestion, _dia, escala, anchoNombre, ancho, lineaAhora);
        }

        private void Linea(double x, double grosor, string color)
        {
            var linea = new Rectangle { Width = grosor, Fill = (Brush)FindResource(color) };
            linea.SetBinding(HeightProperty, new System.Windows.Data.Binding(nameof(ActualHeight)) { Source = TablaGrid });
            Canvas.SetLeft(linea, x);
            LineasCanvas.Children.Add(linea);
        }
    }
}
