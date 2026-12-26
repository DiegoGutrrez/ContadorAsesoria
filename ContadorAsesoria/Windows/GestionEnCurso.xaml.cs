using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using ContadorAsesoria.Windows;
using ContadorAsesoria.Windows.Utils;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ContadorAsesoria
{
    /// <summary>
    /// Cronómetro de la gestión en curso: una ventana sin marco, azul mientras cuenta y ámbar en pausa.
    /// Se mueve arrastrándola. Con "ventana_flotante" se queda encima de los demás programas.
    /// </summary>
    public partial class GestionEnCurso : Window
    {
        private Screen _parentScreen;
        private Gestion _gestionActual;
        private Pausa _pausaActual = new Pausa();
        private readonly DispatcherTimer _relojTimer;
        private readonly Stopwatch _stopwatch = new();

        /// <summary>El de la fila o el de la grande, según el tamaño elegido.</summary>
        private readonly TextBlock timerText;
        private readonly Run _segundos;
        private readonly Run _horasYMinutos = new();

        /// <summary>
        /// Tiempo contado aparte del cronómetro: el de antes de abrir esta ventana, si la gestión se ha
        /// recuperado, y lo que se descuenta por ausencias.
        /// </summary>
        private TimeSpan _contadoAntes;

        /// <summary>Copia en disco, para recuperar la gestión tras un cuelgue o un apagón.</summary>
        private readonly GestionPendiente _pendiente;
        private readonly DispatcherTimer _registroTimer;

        private readonly Inactividad _inactividad;
        private readonly DispatcherTimer _inactividadTimer;
        private bool _preguntando;

        private TimeSpan Contado => _contadoAntes + _stopwatch.Elapsed;

        private bool EnPausa => _pausaActual.FechaInicio != DateTime.MinValue;

        /// <summary>La gestión ya se ha guardado o descartado: la ventana puede cerrarse.</summary>
        private bool _terminada;

        /// <summary>Windows se apaga: la ventana se cierra sin preguntar y la gestión queda a medias en disco.</summary>
        private bool _apagando;

        public GestionEnCurso(GestionPendiente pendiente, Screen screen)
        {
            _pendiente = pendiente;
            _gestionActual = pendiente.Gestion;
            _contadoAntes = pendiente.Contado;
            _parentScreen = screen;

            InitializeComponent();

            Topmost = Global.GlobalConfiguration.ventana_flotante;

            int tamaño = Global.GlobalConfiguration.tamaño_gestion_en_curso;
            bool grande = tamaño == 2;
            timerText = grande ? GrandeTiempoText : FilaTiempoText;
            _segundos = new Run { FontSize = grande ? 27 : 18, FontWeight = FontWeights.Bold };
            timerText.Inlines.Add(_horasYMinutos);
            timerText.Inlines.Add(new Run(" ") { FontSize = 14 });
            timerText.Inlines.Add(_segundos);
            MostrarDatos(pequeña: tamaño == 0, grande);

            if (pendiente.EnPausaDesde is DateTime inicioPausa)
                _pausaActual.FechaInicio = inicioPausa;
            else
                _stopwatch.Start();

            _relojTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _relojTimer.Tick += (_, _) => MostrarTiempo();
            _relojTimer.Start();
            MostrarTiempo();
            MostrarEstado();

            _registroTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _registroTimer.Tick += (_, _) => Registrar();
            _registroTimer.Start();

            _inactividad = new Inactividad(
                TimeSpan.FromMinutes(Global.GlobalConfiguration.minutos_inactividad), Contado, DateTime.Now);
            _inactividadTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _inactividadTimer.Tick += (_, _) => PreguntarAusencia();
            _inactividadTimer.Start();

            System.Windows.Application.Current.SessionEnding += Aplicacion_SessionEnding;
        }

        private void Registrar()
        {
            // Si se apaga el equipo mientras no hay nadie, se recupera como estaba al dejar de usarlo.
            if (!EnPausa && _inactividad.SinUsar)
                _pendiente.Registrar(_inactividad.Contado, null, _inactividad.UltimoUso);
            else
                _pendiente.Registrar(Contado, EnPausa ? _pausaActual.FechaInicio : null, DateTime.Now);
        }

        /// <summary>
        /// Si se acaba de volver de una ausencia, pregunta qué hacer con ese tiempo.
        /// Devuelve false si la gestión ya no sigue en curso.
        /// </summary>
        private bool PreguntarAusencia()
        {
            if (_terminada || _apagando)
                return false;

            if (_preguntando || EnPausa || _inactividad.Comprobar(Contado, DateTime.Now) is not Ausencia ausencia)
                return true;

            _preguntando = true;
            try
            {
                // Minimizada, escondería también la pregunta.
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;

                var aviso = new AvisoAusencia(_gestionActual, ausencia) { Owner = this };
                aviso.ShowDialog();
                if (_apagando)
                    return false;

                switch (aviso.Decision)
                {
                    case AvisoAusencia.Opcion.Finalizar:
                        FinalizarYCerrar(ausencia.Desde, ausencia.Contado);
                        return false;
                    case AvisoAusencia.Opcion.Descontar:
                        _gestionActual.Pausas.Add(new Pausa { FechaInicio = ausencia.Desde, FechaFin = ausencia.Hasta });
                        _contadoAntes += ausencia.Contado - ausencia.ContadoAlVolver;
                        break;
                    default:
                        // Cuenta la ausencia entera aunque el cronómetro se parase con el equipo suspendido.
                        _contadoAntes += ausencia.Contado + ausencia.Duracion - ausencia.ContadoAlVolver;
                        break;
                }

                _inactividad.Reiniciar(Contado, DateTime.Now);
                Registrar();
                return true;
            }
            finally
            {
                _preguntando = false;
            }
        }

        // ------------------------------------------------------------
        //  Aspecto
        // ------------------------------------------------------------

        private void MostrarDatos(bool pequeña, bool grande)
        {
            FilaPanel.Visibility = grande ? Visibility.Collapsed : Visibility.Visible;
            GrandePanel.Visibility = grande ? Visibility.Visible : Visibility.Collapsed;
            FilaDatosPanel.Visibility = pequeña ? Visibility.Collapsed : Visibility.Visible;
            if (pequeña)
                FilaTiempoText.Margin = new Thickness(0, 0, 20, 0);
            else
                Tarjeta.Width = 440;

            string empresa = _gestionActual.Empresa.Nombre, tipo = _gestionActual.Tipo.Nombre;
            DateTime inicio = _gestionActual.FechaInicio;
            FilaEmpresaText.Text = GrandeEmpresaText.Text = empresa;
            FilaTipoText.Text = GrandeTipoText.Text = tipo;
            GrandeInicioText.Text = inicio.Date == DateTime.Today
                ? $"Desde las {Formato.Hora(inicio)}"
                : $"Desde el {Formato.Dia(inicio)} a las {Formato.Hora(inicio)}";

            // Lo que no cabe, o no se muestra en la pequeña, sale al pasar el ratón.
            Tarjeta.ToolTip = $"{empresa}\n{tipo}\n{GrandeInicioText.Text}";
        }

        private void MostrarTiempo()
        {
            TimeSpan contado = Contado;
            _horasYMinutos.Text = Formato.TiempoCorto(contado);
            _segundos.Text = $"{contado.Seconds:00}";
        }

        /// <summary>Azul contando y ámbar en pausa.</summary>
        private void MostrarEstado()
        {
            Tarjeta.Background = (Brush)FindResource(EnPausa ? "PausaBrush" : "AccentBrush");
            Tarjeta.Foreground = EnPausa ? (Brush)FindResource("TextBrush") : Brushes.White;
            GrandeFinalizarBtn.Background = GrandeFinalizarBtn.BorderBrush = Tarjeta.Foreground;
            GrandeFinalizarBtn.Foreground = EnPausa ? Brushes.White : Tarjeta.Background;

            string accion = EnPausa ? "Reanudar" : "Pausar";
            FilaPausarIcono.Datos = GrandePausarIcono.Datos = (Geometry)FindResource(EnPausa ? "IconoIniciar" : "IconoPausar");
            FilaPausarBtn.ToolTip = GrandePausarText.Text = accion;
            AutomationProperties.SetName(FilaPausarBtn, accion);
            AutomationProperties.SetName(GrandePausarBtn, accion);
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();

        // ------------------------------------------------------------
        //  Botones
        // ------------------------------------------------------------

        private void PausarReanudar_Click(object sender, RoutedEventArgs e)
        {
            if (EnPausa)
                ResumeButton_Click(sender, e);
            else
                PauseButton_Click(sender, e);
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            // Al volver se puede pulsar un botón antes de que salte el aviso.
            if (!PreguntarAusencia())
                return;

            _stopwatch.Stop();
            _pausaActual.FechaInicio = DateTime.Now;
            MostrarTiempo();
            MostrarEstado();
            Registrar();
        }

        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            _stopwatch.Start();
            _pausaActual.FechaFin = DateTime.Now;
            _gestionActual.Pausas.Add(_pausaActual);
            _pausaActual = new Pausa();
            MostrarEstado();
            _inactividad.Reiniciar(Contado, DateTime.Now);
            Registrar();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            if (PreguntarAusencia())
                FinalizarYCerrar(DateTime.Now, Contado);
        }

        private void FinalizarYCerrar(DateTime fin, TimeSpan contado)
        {
            Finalizar(fin, contado);
            MainView.FinEvent?.Invoke(_gestionActual);
            _pendiente.Borrar();
            Close();
        }

        /// <summary>Para el cronómetro y completa los datos de la gestión.</summary>
        private void Finalizar(DateTime fin, TimeSpan contado)
        {
            _terminada = true;
            _registroTimer.Stop();
            _inactividadTimer.Stop();
            _relojTimer.Stop();
            _stopwatch.Stop();

            if (EnPausa)
            {
                _pausaActual.FechaFin = fin;
                _gestionActual.Pausas.Add(_pausaActual);
                _pausaActual = new Pausa();
            }

            _gestionActual.FechaFin = fin;
            _gestionActual.TiempoTotal = Gestion.FormatearTiempo(contado);

            // Si se va la luz mientras se intenta guardar, se recupera ya terminada.
            _pendiente.Registrar(contado, null, fin);
        }

        /// <summary>
        /// Cerrar con Alt+F4 o desde la barra de tareas perdía la gestión y dejaba el programa abierto sin ninguna ventana.
        /// </summary>
        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (_terminada || _apagando)
                return;

            if (_preguntando)
            {
                e.Cancel = true;
                return;
            }

            if (!EnPausa && _inactividad.Comprobar(Contado, DateTime.Now) != null)
            {
                // Con la ventana a medio cerrar no se puede preguntar: se deja abierta y se vuelve a cerrar después.
                e.Cancel = true;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (PreguntarAusencia())
                        Close();
                }));
                return;
            }

            _preguntando = true;
            var respuesta = Mensaje.Mostrar("Hay una gestión en curso. ¿Quiere guardarla antes de cerrar?",
                "Si no la guarda, se pierde el tiempo contado.", error: false, si: "Guardar", no: "Descartar", cancelar: true, dueña: this);
            _preguntando = false;

            if (_apagando)
                return;

            if (respuesta == MessageBoxResult.Yes)
            {
                Finalizar(DateTime.Now, Contado);
                MainView.FinEvent?.Invoke(_gestionActual);
                _pendiente.Borrar();
            }
            else if (respuesta == MessageBoxResult.No)
            {
                _terminada = true;
                _pendiente.Borrar();
                MainView.FinEvent?.Invoke(null);
            }
            else
            {
                e.Cancel = true;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            System.Windows.Application.Current.SessionEnding -= Aplicacion_SessionEnding;
            _relojTimer.Stop();
            _registroTimer.Stop();
            _inactividadTimer.Stop();
            _pendiente.Dispose();
            base.OnClosed(e);
        }

        /// <summary>
        /// Al apagar o cerrar sesión no se puede preguntar: queda a medias y se ofrece recuperarla en el
        /// próximo arranque. WPF cierra el programa a continuación, aunque Windows cancele el apagado.
        /// </summary>
        private void Aplicacion_SessionEnding(object sender, SessionEndingCancelEventArgs e)
        {
            if (_terminada)
                return;

            Registrar();
            _apagando = true;
        }

        // ------------------------------------------------------------
        //  Posición
        // ------------------------------------------------------------

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (Global.GlobalConfiguration.ventana_flotante)
                Colocar(ZonaDeTrabajo(), (WindowPosition)Global.GlobalConfiguration.posicion_gestion_en_curso);
            else
                Centrar();
        }

        /// <summary>
        /// Zona libre de la pantalla en unidades de WPF: Windows la da en píxeles, que no son lo mismo con la
        /// pantalla ampliada al 125 %.
        /// </summary>
        private Rect ZonaDeTrabajo()
        {
            var zona = _parentScreen.WorkingArea;
            var escala = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            return new Rect(escala.Transform(new Point(zona.Left, zona.Top)), escala.Transform(new Point(zona.Right, zona.Bottom)));
        }

        /// <summary>En el centro de la ventana principal, o de la pantalla si está maximizada.</summary>
        private void Centrar()
        {
            var principal = Global.mainWindow;
            Rect zona = principal.WindowState == WindowState.Normal
                ? new Rect(principal.Left, principal.Top, principal.ActualWidth, principal.ActualHeight)
                : ZonaDeTrabajo();
            Left = zona.Left + (zona.Width - ActualWidth) / 2;
            Top = zona.Top + (zona.Height - ActualHeight) / 2;
        }

        /// <summary>La separación con el borde de la pantalla es el margen de la sombra.</summary>
        private void Colocar(Rect zona, WindowPosition posicion)
        {
            Left = posicion switch
            {
                WindowPosition.TopLeft or WindowPosition.BottomLeft => zona.Left,
                WindowPosition.TopCenter or WindowPosition.BottomCenter => zona.Left + (zona.Width - ActualWidth) / 2,
                _ => zona.Right - ActualWidth
            };
            Top = posicion is WindowPosition.TopLeft or WindowPosition.TopCenter or WindowPosition.TopRight
                ? zona.Top
                : zona.Bottom - ActualHeight;
        }

        /// <summary>
        /// Al pasar de 9:59 a 10:00, o al cambiar el tamaño de la interfaz, crece hacia dentro de la pantalla.
        /// </summary>
        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (!IsLoaded)
                return;

            var (x, y) = (0.5, 0.5);
            if (Global.GlobalConfiguration.ventana_flotante)
            {
                var posicion = (WindowPosition)Global.GlobalConfiguration.posicion_gestion_en_curso;
                x = posicion switch
                {
                    WindowPosition.TopLeft or WindowPosition.BottomLeft => 0,
                    WindowPosition.TopCenter or WindowPosition.BottomCenter => 0.5,
                    _ => 1
                };
                y = posicion is WindowPosition.TopLeft or WindowPosition.TopCenter or WindowPosition.TopRight ? 0 : 1;
            }
            Left -= (sizeInfo.NewSize.Width - sizeInfo.PreviousSize.Width) * x;
            Top -= (sizeInfo.NewSize.Height - sizeInfo.PreviousSize.Height) * y;
        }

        public enum WindowPosition
        {
            TopLeft,
            TopCenter,
            TopRight,
            BottomLeft,
            BottomCenter,
            BottomRight
        }
    }
}
