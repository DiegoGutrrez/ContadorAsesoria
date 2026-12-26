using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Punto = ContadorAsesoria.Model.TiemposEditables.Punto;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Regla con el horario de una gestión. El inicio, el fin y los extremos de cada pausa se arrastran, se
    /// mueven con las flechas o se escriben. El cálculo está en <see cref="TiemposEditables"/>.
    /// </summary>
    public partial class ReglaTiempos : UserControl
    {
        private const double AltoMarcas = 64, ArribaTramo = 8, AltoTramo = 44;

        /// <summary>Mitad de la zona sensible de cada punto.</summary>
        private const double MediaAsa = 14;

        private EscalaTiempos _escala = new(DateTime.Today, DateTime.Today.AddDays(1));
        private readonly Dictionary<Punto, Thumb> _asas = new();
        private readonly List<CampoHora> _campos = new();
        private readonly List<(Punto Punto, TextBlock Texto)> _dias = new();
        private DatePicker? _diaFin;
        private bool _poniendo;

        // Mientras se arrastra
        private Punto? _arrastrado;
        private DateTime _original;
        private double _desfase;

        public TiemposEditables Tiempos { get; private set; } = new(new Gestion(), DateTime.Today);

        /// <summary>Ha cambiado algún tiempo.</summary>
        public event EventHandler? Cambiado;

        public ReglaTiempos()
        {
            InitializeComponent();
            CrearCampos();
        }

        // ------------------------------------------------------------
        //  Lo que usan las vistas
        // ------------------------------------------------------------

        /// <summary>Con <paramref name="diaNueva"/>, la gestión aún no tiene horas y son de ese día.</summary>
        public void Cargar(Gestion gestion, DateTime? diaNueva = null)
        {
            Tiempos = new TiemposEditables(gestion, diaNueva);
            Cobrar = gestion.Cobrar;
            CrearCampos();
            Encuadrar();
            Actualizar();
        }

        /// <summary>Tramos lisos si se cobra y rayados si no.</summary>
        public static readonly DependencyProperty CobrarProperty = DependencyProperty.Register(
            nameof(Cobrar), typeof(bool), typeof(ReglaTiempos), new PropertyMetadata(true, (d, _) => ((ReglaTiempos)d).Dibujar()));

        public bool Cobrar { get => (bool)GetValue(CobrarProperty); set => SetValue(CobrarProperty, value); }

        /// <summary>Encima de la regla, el día y el tiempo total.</summary>
        public bool MostrarCabecera
        {
            get => CabeceraPanel.Visibility == Visibility.Visible;
            set => CabeceraPanel.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>Lo que va a la derecha de las horas, por ejemplo el botón de eliminar.</summary>
        public object? Pie { get => PiePresenter.Content; set => PiePresenter.Content = value; }

        /// <summary>Tiempo total como "1:13:22", o "–" si las horas no son correctas.</summary>
        public string Total => Tiempos.TiempoTotal is string total ? Formato.Tiempo(total) : "–";

        // ------------------------------------------------------------
        //  Horas escritas
        // ------------------------------------------------------------

        private void CrearCampos()
        {
            _campos.Clear();
            _dias.Clear();
            CamposPanel.Children.Clear();

            _poniendo = true;
            DiaDP.SelectedDate = Tiempos.Inicio.Dia;

            CamposPanel.Children.Add(Grupo(Rotulo("Inicio"), Campo(Tiempos.Inicio, "Inicio")));
            foreach (var pausa in Tiempos.Pausas)
            {
                var quitar = new Button
                {
                    Style = (Style)FindResource("DangerButtonStyle"),
                    Width = 44,
                    Height = 44,
                    Padding = new Thickness(0),
                    ToolTip = "Quitar pausa",
                    Content = new Icono { Datos = (Geometry)FindResource("IconoQuitar"), Trazo = true, Width = 18, Height = 18 }
                };
                AutomationProperties.SetName(quitar, "Quitar pausa");
                quitar.Click += (_, _) => QuitarPausa(pausa);
                CamposPanel.Children.Add(Grupo(
                    Rotulo("Pausa de"), Campo(pausa.Inicio, "Inicio de la pausa"), Dia(pausa.Inicio),
                    Rotulo("a"), Campo(pausa.Fin, "Fin de la pausa"), Dia(pausa.Fin), quitar));
            }

            _diaFin = new DatePicker
            {
                Style = (Style)FindResource("FilterDatePickerStyle"),
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Width = 146,
                SelectedDate = Tiempos.Fin.Dia
            };
            AutomationProperties.SetName(_diaFin, "Día de fin");
            _diaFin.SelectedDateChanged += DiaFin_SelectedDateChanged;
            CamposPanel.Children.Add(Grupo(Rotulo("Fin"), Campo(Tiempos.Fin, "Fin"), Rotulo("del día"), _diaFin));

            var añadir = new Button { Style = (Style)FindResource("SecondaryButtonStyle"), Height = 44 };
            añadir.Content = Grupo(
                new Icono { Datos = (Geometry)FindResource("IconoMas"), Trazo = true, Width = 16, Height = 16 },
                new TextBlock { Text = "Añadir pausa" });
            añadir.Click += AñadirPausa_Click;
            CamposPanel.Children.Add(añadir);
            _poniendo = false;
        }

        private static StackPanel Grupo(params UIElement[] elementos)
        {
            var grupo = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (FrameworkElement elemento in elementos)
            {
                elemento.Margin = new Thickness(grupo.Children.Count == 0 ? 0 : 8, 0, 0, 0);
                elemento.VerticalAlignment = VerticalAlignment.Center;
                grupo.Children.Add(elemento);
            }
            return grupo;
        }

        private static TextBlock Rotulo(string texto) => new() { Text = texto, FontSize = 16 };

        private CampoHora Campo(Punto punto, string nombre)
        {
            var campo = new CampoHora(Tiempos, punto);
            AutomationProperties.SetName(campo, nombre);
            campo.Escrita += (_, _) =>
            {
                EncuadrarSiSeSale();
                Actualizar();
            };
            _campos.Add(campo);
            return campo;
        }

        /// <summary>Día de una pausa, que solo se ve si no es el de inicio.</summary>
        private TextBlock Dia(Punto punto)
        {
            var texto = new TextBlock { FontSize = 14, Foreground = (Brush)FindResource("MutedBrush") };
            _dias.Add((punto, texto));
            return texto;
        }

        private void AñadirPausa_Click(object sender, RoutedEventArgs e)
        {
            var nueva = Tiempos.AñadirPausa();
            CrearCampos();
            Actualizar();
            if (nueva.Inicio.Valor == null)
                _campos.First(c => c.Punto == nueva.Inicio).Focus();
        }

        private void QuitarPausa(TiemposEditables.Descanso pausa)
        {
            Tiempos.QuitarPausa(pausa);
            CrearCampos();
            Actualizar();
        }

        private void DiaDP_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (_poniendo)
                return;

            Tiempos.CambiarDia(DiaDP.SelectedDate);
            _poniendo = true;
            _diaFin!.SelectedDate = Tiempos.Fin.Dia;
            _poniendo = false;
            Encuadrar();
            Actualizar();
        }

        private void DiaFin_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
        {
            // Borrar el día de fin es volver al de inicio.
            if (_poniendo)
                return;

            Tiempos.CambiarDiaFin(_diaFin!.SelectedDate ?? Tiempos.Inicio.Dia);
            Encuadrar();
            Actualizar();
        }

        // ------------------------------------------------------------
        //  Dibujo
        // ------------------------------------------------------------

        private void Encuadrar()
        {
            if (Tiempos.EnOrden() != null)
                _escala = EscalaTiempos.Para(Tiempos.Inicio.Valor!.Value, Tiempos.Fin.Valor!.Value);
        }

        private void EncuadrarSiSeSale()
        {
            if (Tiempos.EnOrden() != null && !(_escala.Contiene(Tiempos.Inicio.Valor!.Value) && _escala.Contiene(Tiempos.Fin.Valor!.Value)))
                Encuadrar();
        }

        /// <summary>Pone en pantalla los tiempos y avisa a la vista.</summary>
        private void Actualizar()
        {
            foreach (var campo in _campos)
                campo.Mostrar();

            foreach (var (punto, texto) in _dias)
            {
                texto.Text = Formato.Dia(punto.Dia);
                texto.Visibility = punto.Valor != null && punto.Dia != Tiempos.Inicio.Dia ? Visibility.Visible : Visibility.Collapsed;
            }

            var visible = Tiempos.PideDiaFin ? Visibility.Visible : Visibility.Collapsed;
            var grupoFin = (StackPanel)_diaFin!.Parent;
            grupoFin.Children[2].Visibility = grupoFin.Children[3].Visibility = visible;

            TotalRun.Text = Total;

            // Mientras faltan horas basta con el aviso de la regla: aún no hay ningún error.
            bool faltan = _campos.Any(c => c.Text.Trim().Length == 0);
            string? error = Tiempos.Error;
            ErrorText.Text = error;
            ErrorText.Visibility = error != null && !faltan ? Visibility.Visible : Visibility.Collapsed;

            Dibujar();
            Cambiado?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Al intentar guardar: también explica las horas que faltan y va a la primera.</summary>
        public void MostrarError()
        {
            ErrorText.Text = Tiempos.Error;
            ErrorText.Visibility = Visibility.Visible;
            ErrorText.BringIntoView();
            _campos.FirstOrDefault(c => c.Text.Trim().Length == 0)?.Focus();
        }

        private void Lienzo_SizeChanged(object sender, SizeChangedEventArgs e) => Dibujar();

        private double X(DateTime hora) => _escala.Posicion(hora) * Lienzo.ActualWidth;

        private void Dibujar()
        {
            MarcasCanvas.Children.Clear();
            TramosCanvas.Children.Clear();
            var puntos = Tiempos.EnOrden();
            AvisoText.Visibility = puntos == null ? Visibility.Visible : Visibility.Collapsed;
            AvisoText.Text = Tiempos.Error == null
                ? "Las horas de esta gestión no están en orden. Se puede guardar así, o corregirlas abajo."
                : _campos.Any(c => c.Text.Trim().Length == 0)
                    ? "Escriba las horas que faltan."
                    : "Corrija las horas para ver la regla.";

            if (Lienzo.ActualWidth <= 0)
                return;

            if (puntos == null)
            {
                AsasCanvas.Children.Clear();
                _asas.Clear();
                Globo.Visibility = Visibility.Collapsed;
                return;
            }

            DibujarMarcas();
            for (int i = 0; i < puntos.Count - 1; i++)
            {
                if (i % 2 == 0)
                    DibujarTramo(puntos[i].Valor!.Value, puntos[i + 1].Valor!.Value);
                else
                    DibujarPausa(puntos[i].Valor!.Value, puntos[i + 1].Valor!.Value);
            }
            DibujarAsas(puntos);
        }

        private void DibujarMarcas()
        {
            var linea = (Brush)FindResource("MarcaReglaBrush");
            var gris = (Brush)FindResource("MutedBrush");
            foreach (DateTime marca in _escala.Marcas(Lienzo.ActualWidth))
            {
                Poner(MarcasCanvas, new Rectangle { Width = 1, Height = AltoMarcas, Fill = linea }, X(marca), 0);

                // El final del día es la medianoche del siguiente. Si la gestión sigue, se dice qué día empieza.
                bool medianoche = marca.TimeOfDay == TimeSpan.Zero;
                string texto = !medianoche ? Formato.Hora(marca)
                    : marca == _escala.Hasta ? "24:00"
                    : marca.Date == Tiempos.Inicio.Dia ? "0:00" : Formato.Dia(marca);
                var hora = new TextBlock { Text = texto, FontSize = 14, Foreground = gris };
                System.Windows.Documents.Typography.SetNumeralAlignment(hora, FontNumeralAlignment.Tabular);
                Poner(MarcasCanvas, hora, X(marca) - Medir(hora).Width / 2, 70);
            }
        }

        private void DibujarTramo(DateTime desde, DateTime hasta)
        {
            var tramo = new Rectangle
            {
                Width = Math.Max(1, X(hasta) - X(desde)),
                Height = AltoTramo,
                Fill = (Brush)FindResource(Cobrar ? "AccentBrush" : "NoCobrarBrush"),
                Stroke = (Brush)FindResource("AccentBrush"),
                StrokeThickness = 2
            };
            Poner(TramosCanvas, tramo, X(desde), ArribaTramo);
        }

        private void DibujarPausa(DateTime desde, DateTime hasta)
        {
            double ancho = X(hasta) - X(desde);
            Poner(TramosCanvas, new Rectangle { Width = ancho, Height = 2, Fill = (Brush)FindResource("AccentBrush") }, X(desde), 29);

            var texto = new TextBlock { Text = "Pausa, " + Formato.Duracion(hasta - desde), FontSize = 15 };
            double anchoTexto = Medir(texto).Width;
            if (anchoTexto + 12 < ancho)
                Poner(TramosCanvas, texto, X(desde) + (ancho - anchoTexto) / 2, 7);
        }

        /// <summary>Se reutilizan las que ya hay: cambiarlas soltaría la que se está arrastrando o tiene el foco.</summary>
        private void DibujarAsas(IReadOnlyList<Punto> puntos)
        {
            foreach (var sobra in _asas.Keys.Except(puntos).ToList())
            {
                AsasCanvas.Children.Remove(_asas[sobra]);
                _asas.Remove(sobra);
            }

            for (int i = 0; i < puntos.Count; i++)
            {
                Punto punto = puntos[i];
                if (!_asas.TryGetValue(punto, out var asa))
                {
                    asa = new Thumb { Style = (Style)Resources["AsaStyle"] };
                    asa.DragStarted += (_, _) => Coger(punto, Mouse.GetPosition(Lienzo).X);
                    asa.DragDelta += (_, _) => Arrastrar(Mouse.GetPosition(Lienzo).X);
                    asa.DragCompleted += (_, _) => Soltar();
                    asa.PreviewKeyDown += (_, e) => Asa_PreviewKeyDown(punto, e);
                    _asas[punto] = asa;
                    AsasCanvas.Children.Add(asa);
                }

                // Entre dos puntos muy juntos, la mitad del hueco es de cada uno.
                double x = X(punto.Valor!.Value);
                double izquierda = i == 0 ? MediaAsa : Math.Clamp((x - X(puntos[i - 1].Valor!.Value)) / 2, 4, MediaAsa);
                double derecha = i == puntos.Count - 1 ? MediaAsa : Math.Clamp((X(puntos[i + 1].Valor!.Value) - x) / 2, 4, MediaAsa);
                asa.Width = izquierda + derecha;
                asa.Padding = new Thickness(izquierda, 0, 0, 0);
                asa.TabIndex = i;
                Canvas.SetLeft(asa, x - izquierda);

                string nombre = i == 0 ? "Inicio" : i == puntos.Count - 1 ? "Fin" : i % 2 == 1 ? "Inicio de la pausa" : "Fin de la pausa";
                AutomationProperties.SetName(asa, $"{nombre}, {Formato.Hora(punto.Valor.Value)}. Flechas para mover un minuto");
            }

            Globo.Visibility = _arrastrado != null ? Visibility.Visible : Visibility.Collapsed;
            if (_arrastrado?.Valor is DateTime hora)
            {
                GloboText.Text = Formato.Hora(hora);
                Canvas.SetLeft(Globo, X(hora) - Medir(Globo).Width / 2);
            }
        }

        private static void Poner(Canvas lienzo, UIElement elemento, double x, double y)
        {
            Canvas.SetLeft(elemento, x);
            Canvas.SetTop(elemento, y);
            lienzo.Children.Add(elemento);
        }

        /// <summary>Tamaño que tendrá un texto, con la letra de la regla aunque todavía no esté dentro.</summary>
        private Size Medir(FrameworkElement elemento)
        {
            if (elemento is TextBlock texto)
                texto.FontFamily = FontFamily;
            elemento.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return elemento.DesiredSize;
        }

        // ------------------------------------------------------------
        //  Arrastrar y mover con las flechas
        // ------------------------------------------------------------

        private void Coger(Punto punto, double x)
        {
            _arrastrado = punto;
            _original = punto.Valor!.Value;
            _desfase = x - X(_original);
            _asas[punto].Focus();
            Dibujar();
        }

        private void Arrastrar(double x)
        {
            if (_arrastrado == null || Lienzo.ActualWidth <= 0)
                return;

            Tiempos.Arrastrar(_arrastrado, _escala.Hora((x - _desfase) / Lienzo.ActualWidth), _original);
            Actualizar();
        }

        private void Soltar()
        {
            _arrastrado = null;
            Encuadrar();
            Dibujar();
        }

        private void Asa_PreviewKeyDown(Punto punto, KeyEventArgs e)
        {
            int minutos = e.Key switch { Key.Left => -1, Key.Right => 1, _ => 0 };
            if (minutos == 0 || _arrastrado != null)
                return;

            e.Handled = true;
            Tiempos.MoverMinutos(punto, minutos);
            EncuadrarSiSeSale();
            Actualizar();
        }
    }
}
