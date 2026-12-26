using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ContadorAsesoria.Components
{
    /// <summary>
    /// Aviso de que hay una versión nueva, ya descargada. Va en la ventana principal, que se oculta con una
    /// gestión en curso: nunca sale mientras se está contando.
    /// </summary>
    public partial class AvisoActualizacion : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>La que se ha dejado para otro momento. No vuelve a salir sola hasta abrir otra vez el programa.</summary>
        private Version? _descartada;

        public AvisoActualizacion()
        {
            InitializeComponent();
        }

        /// <summary>Busca ahora y cada seis horas: hay quien deja el programa abierto varios días.</summary>
        public void BuscarPeriodicamente()
        {
            if (!Actualizador.Instalado)
                return;

            var temporizador = new DispatcherTimer { Interval = TimeSpan.FromHours(6) };
            temporizador.Tick += async (_, _) => await BuscarAsync();
            temporizador.Start();
            _ = BuscarAsync();
        }

        /// <param name="pedido">Lo ha pedido el usuario: se avisa aunque antes la dejara para otro momento.</param>
        public async Task<Actualizador.Resultado> BuscarAsync(bool pedido = false)
        {
            var resultado = await Actualizador.ComprobarAsync();
            if (resultado == Actualizador.Resultado.Descargada && (pedido || Actualizador.VersionPendiente != _descartada))
            {
                VersionText.Text = $"Versión {Actualizador.VersionPendiente} disponible";
                Visibility = Visibility.Visible;
            }

            return resultado;
        }

        private void AhoraNoBtn_Click(object sender, RoutedEventArgs e)
        {
            _descartada = Actualizador.VersionPendiente;
            Visibility = Visibility.Collapsed;
        }

        private void InstalarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Actualizador.AbiertoDosVeces())
            {
                Mensaje.Mostrar("El programa está abierto dos veces", "Cierre la otra ventana y vuelva a pulsar Instalar.", error: false);
                return;
            }

            if (Mensaje.Mostrar($"¿Instalar la versión {Actualizador.VersionPendiente}?",
                    "El programa se cerrará y se volverá a abrir en unos segundos. Si está modificando algo, guárdelo antes.",
                    error: false, si: "Instalar", no: "Ahora no") != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Actualizador.Instalar();
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se ha podido abrir el instalador.");
                Mensaje.Error("No se ha podido instalar la versión nueva", ex,
                    "Windows no ha dejado abrir el instalador. Puede seguir usando la versión actual.");
            }
        }
    }
}
