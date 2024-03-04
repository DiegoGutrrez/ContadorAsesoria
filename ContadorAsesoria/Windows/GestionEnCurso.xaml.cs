using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using System;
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

namespace ContadorAsesoria
{
    /// <summary>
    /// Interaction logic for GestionEnCurso.xaml
    /// </summary>
    public partial class GestionEnCurso : Window
    {
        private Screen _parentScreen;
        private Gestion gestionActual;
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
            gestionActual = gestion;
            _parentScreen = screen;

            InitializeComponent();

            empresaTB.Text = gestion.Empresa.Nombre;
            tipoTB.Text = gestion.Tipo.Nombre;
            horainicioTB.Text = "Iniciado a las " + gestion.FechaInicio.ToString("HH:mm");

            _timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));

            _stopwatch = new Stopwatch();

            _stopwatch.Start();

            _timerTask = UpdateTimer();


            stopButton.Visibility = Visibility.Visible;

            pauseButton.Visibility = Visibility.Visible;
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
            ResumeButton.Visibility = Visibility.Visible;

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

                gestionActual.Pausas.Add(_pausaActual);
            }

            if(!_cancellationTokenSource.IsCancellationRequested)
                _cancellationTokenSource.Cancel();
            _cancellationTokenSource.Dispose();

            var timespan = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");

            Debug.WriteLine(timespan);

            gestionActual.FechaFin = DateTime.Now;
            gestionActual.TiempoTotal = _stopwatch.Elapsed.ToString(@"hh\:mm\:ss");

            MainView.FinEvent.Invoke(gestionActual);

            this.Close();
        }

        private void ResumeButton_Click(object sender, RoutedEventArgs e)
        {
            pauseButton.Visibility = Visibility.Visible;
            ResumeButton.Visibility = Visibility.Collapsed;

            _stopwatch.Start();
            _cancellationTokenSource = new();
            _timerTask = UpdateTimer();

            _pausaActual.FechaFin = DateTime.Now;

            gestionActual.Pausas.Add(_pausaActual);

            _pausaActual = new Pausa();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, GWL_STYLE, GetWindowLong(hwnd, GWL_STYLE) & ~WS_SYSMENU);


            /*if (Pequeña)
            {
                Height = 180;
                Width = 250;
            }
            else if (Mediana)
            {
                Height = 400;
                Width = 400;
            }*/

            // Obtener la pantalla en la que se encuentra la ventana que invoca
            /*var screen = System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            var currentScreen = ScreenHandler.GetCurrentScreen(this);
            var screens = Screen.AllScreens;*/
            /*Task.Run(() =>
            {
                while(true)
                {
                    Dispatcher.BeginInvoke(() =>
                    {
                        // Obtener las coordenadas de la esquina inferior izquierda de la ventana
                        double windowLeft = Left;
                        double windowBottom = Top + Height;

                        // Obtener la pantalla en la que se encuentra la esquina inferior izquierda de la ventana
                        Screen screen = Screen.FromPoint(new System.Drawing.Point((int)windowLeft, (int)windowBottom));

                        Debug.WriteLine("#- " + screen.DeviceName);

                    });
                    Thread.Sleep(1000);
                }
                
                
            });*/

            SetWindowToScreenBottomRight(_parentScreen);


            // Establecer la posición de la ventana
            //Left = screen.WorkingArea.Left;
            //Top = screen.WorkingArea.Bottom - Height;
            /*Left = 0;
            Top = SystemParameters.WorkArea.Height - Height;*/
        }

        private void SetWindowToScreenBottomRight(Screen screen)
        {
            // Ajustar la posición de la ventana para que esté en la esquina inferior derecha de la pantalla
            double screenWidth = screen.WorkingArea.Width;
            double screenHeight = screen.WorkingArea.Height;

            double windowWidth = Width;
            double windowHeight = Height;

            Left = screen.WorkingArea.Left + screenWidth - windowWidth;
            Top = screen.WorkingArea.Top + screenHeight - windowHeight;
        }
    }
    }
