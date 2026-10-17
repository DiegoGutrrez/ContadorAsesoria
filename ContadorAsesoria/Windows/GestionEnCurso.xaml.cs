using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;

namespace ContadorAsesoria
{
    /// <summary>
    /// Interaction logic for GestionEnCurso.xaml
    /// </summary>
    public partial class GestionEnCurso : Window
    {
        private Screen _parentScreen;
        private Gestion _gestionActual;
        private Pausa _pausaActual = new Pausa();
        private Task? _timerTask;
        private readonly PeriodicTimer _timer;
        private CancellationTokenSource _cancellationTokenSource = new();

        private Stopwatch _stopwatch;


        private const int GWL_STYLE = -16;
        private const int WS_SYSMENU = 0x80000;


        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);


        public GestionEnCurso(Gestion gestion, Screen screen)
        {
            _gestionActual = gestion;
            _parentScreen = screen;

            InitializeComponent();

            if (Global.GlobalConfiguration.ventana_flotante)
                Topmost = true;
            

            _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));

            _stopwatch = new Stopwatch();

            _stopwatch.Start();

            _timerTask = UpdateTimer();

        }

        public void CalculatePosition()
        {
            //Centra la ventana secundaria en relación con la ventana principal
            double left = Global.mainWindow.Left + (Global.mainWindow.Width - Width) / 2;
            double top = Global.mainWindow.Top + (Global.mainWindow.Height - Height) / 2;
            Left = left;
            Top = top;
        }



        private async Task UpdateTimer()
        {
            try
            {
                while (await _timer.WaitForNextTickAsync(_cancellationTokenSource.Token))
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        timerText.Text = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");
                    });

                    /*long milisegundos = DateTime.Now.Ticks / TimeSpan.TicksPerMillisecond;
                    Debug.WriteLine("Tiempo actual en milisegundos: " + milisegundos);*/
                }
            }catch (OperationCanceledException){ }
        }


        private async void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            pauseButton.Visibility = Visibility.Collapsed;
            resumeButton.Visibility = Visibility.Visible;

            if (_timerTask is null)
            {
                return;
            }
            _stopwatch.Stop();

            _cancellationTokenSource.Cancel();

            _pausaActual.FechaInicio = DateTime.Now;

            //await _timerTask;

            //_cancellationTokenSource.Dispose();
        }

        private async void StopButton_Click(object sender, RoutedEventArgs e)
        {
            if (_timerTask is null)
            {
                return;
            }

            if(_pausaActual.FechaInicio != DateTime.MinValue)
            {
                _pausaActual.FechaFin = DateTime.Now;

                _gestionActual.Pausas.Add(_pausaActual);
            }

            if(!_cancellationTokenSource.IsCancellationRequested)
                _cancellationTokenSource.Cancel();
            _cancellationTokenSource.Dispose();

            var timespan = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");

            Debug.WriteLine(timespan);

            _gestionActual.FechaFin = DateTime.Now;
            _gestionActual.TiempoTotal = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");

            MainView.FinEvent.Invoke(_gestionActual);

            this.Close();
        }

        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            pauseButton.Visibility = Visibility.Visible;
            resumeButton.Visibility = Visibility.Collapsed;

            _stopwatch.Start();
            _cancellationTokenSource = new();
            _timerTask = UpdateTimer();

            _pausaActual.FechaFin = DateTime.Now;

            _gestionActual.Pausas.Add(_pausaActual);

            _pausaActual = new Pausa();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            

            DibujarInterfaz();

            if (Global.GlobalConfiguration.ventana_flotante)
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                SetWindowLong(hwnd, GWL_STYLE, GetWindowLong(hwnd, GWL_STYLE) & ~WS_SYSMENU);

                SetWindowToScreenPosition(_parentScreen, (WindowPosition)Global.GlobalConfiguration.posicion_gestion_en_curso);
            }
            else
            {
                CalculatePosition();
            }

            if (Global.GlobalConfiguration.tamaño_gestion_en_curso != 0)
            {
                empresaTB.Text = _gestionActual.Empresa.Nombre;
                tipoTB.Text = _gestionActual.Tipo.Nombre;
                horainicioTB.Text = "Iniciado a las " + _gestionActual.FechaInicio.ToString("HH:mm");
            }
                
            stopButton.Visibility = Visibility.Visible;

            pauseButton.Visibility = Visibility.Visible;

            //SetWindowToScreenBottomRight(_parentScreen);


            // Establecer la posición de la ventana
            //Left = screen.WorkingArea.Left;
            //Top = screen.WorkingArea.Bottom - Height;
            /*Left = 0;
            Top = SystemParameters.WorkArea.Height - Height;*/
        }

        private void SetWindowToScreenPosition(Screen screen, WindowPosition position)
        {
            double screenWidth = screen.WorkingArea.Width;
            double screenHeight = screen.WorkingArea.Height;

            double windowWidth = Width;
            double windowHeight = Height;

            switch (position)
            {
                case WindowPosition.TopLeft:
                    Left = screen.WorkingArea.Left;
                    Top = screen.WorkingArea.Top;
                    break;
                case WindowPosition.TopCenter:
                    Left = screen.WorkingArea.Left + (screenWidth - windowWidth) / 2;
                    Top = screen.WorkingArea.Top;
                    break;
                case WindowPosition.TopRight:
                    Left = screen.WorkingArea.Right - windowWidth;
                    Top = screen.WorkingArea.Top;
                    break;
                case WindowPosition.BottomLeft:
                    Left = screen.WorkingArea.Left;
                    Top = screen.WorkingArea.Bottom - windowHeight;
                    break;
                case WindowPosition.BottomCenter:
                    Left = screen.WorkingArea.Left + (screenWidth - windowWidth) / 2;
                    Top = screen.WorkingArea.Bottom - windowHeight;
                    break;
                case WindowPosition.BottomRight:
                    Left = screen.WorkingArea.Right - windowWidth;
                    Top = screen.WorkingArea.Bottom - windowHeight;
                    break;
                default:
                    throw new ArgumentException("Posición de ventana no válida", nameof(position));
            }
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


        private Grid MainGrid;
        private TextBlock empresaTB;
        private TextBlock tipoTB;
        private TextBlock horainicioTB;
        private TextBlock timerText;
        private Button stopButton;
        private Button pauseButton;
        private Button resumeButton;

        // --- Utilidades para aplicar el estilo de la app (Themes/Theme.xaml) ---
        private static Style Estilo(string clave) =>
            System.Windows.Application.Current?.TryFindResource(clave) as Style;

        private static Brush Pincel(string clave, Brush alternativo) =>
            System.Windows.Application.Current?.TryFindResource(clave) as Brush ?? alternativo;


        private void VentanaReducida()
        {
            Width = 270;
            Height = 160;
        }

        private void VentanaPequeña()
        {
            Width = 300;
            Height = 225;
        }

        private void VentanaNormal()
        {
            Width = 390;
            Height = 260;
        }



        public void DibujarInterfaz()
        {
            double letraTexto = 14, letraBoton = 14, letraTimer = 34;

            switch (Global.GlobalConfiguration.tamaño_gestion_en_curso)
            {
                case 0:
                    VentanaReducida();
                    letraTimer = 28;
                    break;
                case 2:
                    VentanaNormal();
                    letraTexto = 15;
                    letraBoton = 15;
                    letraTimer = 38;
                    break;
                default:
                    VentanaPequeña();
                    letraTimer = 32;
                    break;
            }

            bool mostrarInfo = Global.GlobalConfiguration.tamaño_gestion_en_curso != 0;

            // Fondo de la ventana (mismo que el resto de la app)
            Background = Pincel("AppBgBrush", new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF9)));

            // Tarjeta blanca que contiene todo el contenido
            MainGrid = new Grid { Name = "MainGrid" };

            var tarjeta = new Border
            {
                Style = Estilo("CardStyle"),
                Padding = new Thickness(14)
            };
            tarjeta.Child = MainGrid;

            var contenedor = new Grid { Margin = new Thickness(10) };
            contenedor.Children.Add(tarjeta);
            mainGrid.Children.Add(contenedor);

            // Filas: [datos] [cronómetro] [botones]
            if (mostrarInfo)
            {
                MainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                MainGrid.RowDefinitions.Add(new RowDefinition());
                MainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            else
            {
                MainGrid.RowDefinitions.Add(new RowDefinition());
                MainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            int filaTimer = mostrarInfo ? 1 : 0;
            int filaBotones = mostrarInfo ? 2 : 1;

            // --- Empresa / tipo / hora de inicio ---
            if (mostrarInfo)
            {
                var info = new StackPanel();

                empresaTB = new TextBlock
                {
                    Name = "empresaTB",
                    Text = "Empresa de prueba con nombre largo",
                    FontSize = letraTexto + 1,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Pincel("TextBrush", new SolidColorBrush(Color.FromRgb(0x1B, 0x1D, 0x21))),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap
                };

                tipoTB = new TextBlock
                {
                    Name = "tipoTB",
                    Text = "Tipo de prueba",
                    FontSize = letraTexto,
                    Foreground = Pincel("MutedBrush", Brushes.Gray),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap,
                    Margin = new Thickness(0, 4, 0, 0)
                };

                horainicioTB = new TextBlock
                {
                    Name = "horainicioTB",
                    Text = "Hora de inicio: 15:30",
                    FontSize = letraTexto - 2,
                    Foreground = Pincel("MutedBrush", Brushes.Gray),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap,
                    Margin = new Thickness(0, 2, 0, 0)
                };

                info.Children.Add(empresaTB);
                info.Children.Add(tipoTB);
                info.Children.Add(horainicioTB);

                Grid.SetRow(info, 0);
                MainGrid.Children.Add(info);
            }

            // --- Cronómetro ---
            timerText = new TextBlock
            {
                Name = "timerText",
                Text = "00:00:00",
                FontSize = letraTimer,
                FontFamily = new FontFamily("Consolas"),
                FontWeight = FontWeights.Bold,
                Foreground = Pincel("AccentBrush", Brushes.SteelBlue),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(timerText, filaTimer);
            MainGrid.Children.Add(timerText);

            // --- Botones ---
            var gridBotones = new Grid();
            gridBotones.ColumnDefinitions.Add(new ColumnDefinition());
            gridBotones.ColumnDefinitions.Add(new ColumnDefinition());

            stopButton = CrearBoton("stopButton", "Finalizar", "PrimaryButtonStyle", letraBoton, StopButton_Click);
            stopButton.Margin = new Thickness(0, 0, 5, 0);
            stopButton.Visibility = Visibility.Visible;
            Grid.SetColumn(stopButton, 0);
            gridBotones.Children.Add(stopButton);

            pauseButton = CrearBoton("pauseButton", "Pausar", "SecondaryButtonStyle", letraBoton, PauseButton_Click);
            pauseButton.Margin = new Thickness(5, 0, 0, 0);
            pauseButton.Visibility = Visibility.Visible;
            Grid.SetColumn(pauseButton, 1);
            gridBotones.Children.Add(pauseButton);

            resumeButton = CrearBoton("resumeButton", "Reanudar", "SecondaryButtonStyle", letraBoton, ResumeButton_Click);
            resumeButton.Margin = new Thickness(5, 0, 0, 0);
            resumeButton.Visibility = Visibility.Collapsed;
            Grid.SetColumn(resumeButton, 1);
            gridBotones.Children.Add(resumeButton);

            Grid.SetRow(gridBotones, filaBotones);
            MainGrid.Children.Add(gridBotones);
        }


        private Button CrearBoton(string nombre, string texto, string claveEstilo, double letra, RoutedEventHandler handler)
        {
            var boton = new Button
            {
                Name = nombre,
                Content = texto,
                FontSize = letra,
                Height = 36,
                MinWidth = 0,
                Padding = new Thickness(10, 5, 10, 5),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var estilo = Estilo(claveEstilo);
            if (estilo != null)
                boton.Style = estilo;

            boton.Click += handler;
            return boton;
        }

    }
}
