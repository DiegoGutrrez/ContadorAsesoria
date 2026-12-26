using ContadorAsesoria.Windows.Utils;
using ContadorAsesoria.Model;
using NLog;
using NLog.Config;
using NLog.Targets;
using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace ContadorAsesoria
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ConfigurarRegistro();

            DispatcherUnhandledException += App_DispatcherUnhandledException;

            // Las rutas relativas de la configuración ("datos/...") parten siempre de la carpeta del
            // programa, se abra desde donde se abra.
            Directory.SetCurrentDirectory(Archivos.CarpetaAplicacion);

            var ventana = new MainWindow();
            if (ventana.ArranqueCancelado)
                Shutdown();
            else
            {
                ventana.Show();
                Dispatcher.BeginInvoke(new Action(ventana.RecuperarGestiones), DispatcherPriority.ApplicationIdle);
                ventana.AvisoActualizacion.BuscarPeriodicamente();
            }
        }

        private static void ConfigurarRegistro()
        {
            var archivo = new FileTarget("archivo")
            {
                FileName = Path.Combine(Archivos.CarpetaLocal, "registro.txt"),
                ArchiveAboveSize = 1_000_000,
                MaxArchiveFiles = 3,
                Layout = "${longdate} | ${level:uppercase=true:padding=-5} | ${logger:shortName=true} | ${message}${onexception:${newline}${exception:format=tostring}}"
            };

            var configuracion = new LoggingConfiguration();
            configuracion.AddRule(LogLevel.Info, LogLevel.Fatal, archivo);
            LogManager.Configuration = configuracion;
        }

        /// <summary>Un fallo imprevisto en un botón no debe cerrar el programa sin explicación.</summary>
        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Logger.Error(e.Exception, "Error no controlado.");
            Mensaje.Error("Ha ocurrido un error inesperado", e.Exception, "El programa sigue abierto. Si se repite, mire el registro de errores.");
            e.Handled = true;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);
            LogManager.Shutdown();
        }
    }
}
