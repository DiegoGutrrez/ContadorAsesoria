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

            DibujarInterfaz();


            if (Global.GlobalConfiguration.tamaño_gestion_en_curso != 0)
            {
                empresaTB.Text = _gestionActual.Empresa.Nombre;
                tipoTB.Text = _gestionActual.Tipo.Nombre;
                horainicioTB.Text = "Iniciado a las " + _gestionActual.FechaInicio.ToString("HH:mm");
            }
                
            stopButton.Visibility = Visibility.Visible;

            pauseButton.Visibility = Visibility.Visible;

            CalculatePosition();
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

        private List<RowDefinition> filas = new List<RowDefinition>();


        private void VentanaReducida()
        {

            Height = 110; Width = 250;

            RowDefinition rd = new RowDefinition();
            filas.Add(rd);

            rd = new RowDefinition();
            filas.Add(rd);
        }

        private void VentanaPequeña()
        {

            Height = 180; Width = 250;

            RowDefinition rd = new RowDefinition();
            rd.Height = GridLength.Auto;
            filas.Add(rd);

            rd = new RowDefinition();
            rd.Height = GridLength.Auto;
            filas.Add(rd);

            rd = new RowDefinition();
            rd.Height = GridLength.Auto;
            filas.Add(rd);

            rd = new RowDefinition();
            filas.Add(rd);

            rd = new RowDefinition();
            filas.Add(rd);
        }


        private void VentanaNormal()
        {

            Height = 220; Width = 350;

            RowDefinition rd = new RowDefinition();
            rd.Height = new GridLength(25);
            filas.Add(rd);

            rd = new RowDefinition();
            rd.Height = new GridLength(25);
            filas.Add(rd);

            rd = new RowDefinition();
            rd.Height = new GridLength(25);
            filas.Add(rd);

            rd = new RowDefinition();
            filas.Add(rd);

            rd = new RowDefinition();
            filas.Add(rd);
        }



        public void DibujarInterfaz()
        {
            int tamañoLetraTexto = 15, tamañoLetraBotones = 15; 

            MainGrid = new Grid();
            MainGrid.Name = "MainGrid";
            MainGrid.Margin = new Thickness(10, 0, 10, 10);
            //MainGrid.Visibility = Visibility.Collapsed;


            switch (Global.GlobalConfiguration.tamaño_gestion_en_curso)
            {
                case 0:
                    VentanaReducida();
                    break;
                case 1:
                    VentanaPequeña();
                    break;
                case 2:
                    VentanaNormal();
                    tamañoLetraBotones = 16;
                    tamañoLetraTexto = 16;
                    break;
                case 3:

                    break;
                default:
                    break;
            }
                


            foreach(RowDefinition rd in filas)
            {
                MainGrid.RowDefinitions.Add(rd);
            }

            if(Global.GlobalConfiguration.tamaño_gestion_en_curso != 0)
            {
                empresaTB = new TextBlock();
                empresaTB.Name = "empresaTB";
                empresaTB.Text = "Empresa de prueba con nombre largo";
                empresaTB.FontSize = tamañoLetraTexto;
                empresaTB.TextTrimming = TextTrimming.CharacterEllipsis;
                empresaTB.TextWrapping = TextWrapping.NoWrap;
                empresaTB.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(empresaTB, 0);
                MainGrid.Children.Add(empresaTB);

                tipoTB = new TextBlock();
                tipoTB.Name = "tipoTB";
                tipoTB.Text = "Tipo de prueba";
                tipoTB.FontSize = tamañoLetraTexto;
                tipoTB.TextTrimming = TextTrimming.CharacterEllipsis;
                tipoTB.TextWrapping = TextWrapping.NoWrap;
                tipoTB.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(tipoTB, 1);
                MainGrid.Children.Add(tipoTB);

                horainicioTB = new TextBlock();
                horainicioTB.Name = "horainicioTB";
                horainicioTB.Text = "Hora de inicio: 15:30";
                horainicioTB.FontSize = tamañoLetraTexto;
                horainicioTB.TextTrimming = TextTrimming.CharacterEllipsis;
                horainicioTB.TextWrapping = TextWrapping.NoWrap;
                horainicioTB.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(horainicioTB, 2);
                MainGrid.Children.Add(horainicioTB);
            }

            

            timerText = new TextBlock();
            timerText.Name = "timerText";
            timerText.Text = "00:00:00";
            timerText.FontSize = 24;
            timerText.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
            timerText.VerticalAlignment = VerticalAlignment.Center;
            if (Global.GlobalConfiguration.tamaño_gestion_en_curso != 0)
                Grid.SetRow(timerText, 3);

            MainGrid.Children.Add(timerText);

            Grid gridButtons = new Grid();
            gridButtons.RowDefinitions.Add(new RowDefinition());

            gridButtons.ColumnDefinitions.Add(new ColumnDefinition());
            gridButtons.ColumnDefinitions.Add(new ColumnDefinition());

            stopButton = new Button();
            stopButton.Name = "stopButton";
            stopButton.Content = "FINALIZAR";
            stopButton.Width = 100;
            stopButton.Height = 30;
            stopButton.FontSize = tamañoLetraBotones;
            stopButton.FontWeight = FontWeights.SemiBold;
            stopButton.Click += StopButton_Click;
            stopButton.Visibility = Visibility.Visible;
            stopButton.Resources.Add(typeof(Border), new Style(typeof(Border)) { Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(7)) } });
            Grid.SetColumn(stopButton, 0);
            gridButtons.Children.Add(stopButton);

            pauseButton = new Button();
            pauseButton.Name = "pauseButton";
            pauseButton.Content = "Pausar";
            pauseButton.Width = 100;
            pauseButton.Height = 30;
            pauseButton.FontSize = tamañoLetraBotones;
            pauseButton.FontWeight = FontWeights.SemiBold;
            pauseButton.Click += PauseButton_Click;
            pauseButton.Visibility = Visibility.Visible;
            pauseButton.Resources.Add(typeof(Border), new Style(typeof(Border)) { Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(7)) } });
            Grid.SetColumn(pauseButton, 1);
            gridButtons.Children.Add(pauseButton);

            resumeButton = new Button();
            resumeButton.Name = "resumeButton";
            resumeButton.Content = "Reanudar";
            resumeButton.Width = 100;
            resumeButton.Height = 30;
            resumeButton.FontSize = tamañoLetraBotones;
            resumeButton.FontWeight = FontWeights.SemiBold;
            resumeButton.Click += ResumeButton_Click;
            resumeButton.Visibility = Visibility.Collapsed;
            resumeButton.Resources.Add(typeof(Border), new Style(typeof(Border)) { Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(7)) } });
            Grid.SetColumn(resumeButton, 1);
            gridButtons.Children.Add(resumeButton);

            if (Global.GlobalConfiguration.tamaño_gestion_en_curso != 0)
                Grid.SetRow(gridButtons, 4);
            else
                Grid.SetRow(gridButtons, 1);
            MainGrid.Children.Add(gridButtons);

            mainGrid.Children.Add(MainGrid);
        }

    }
}
