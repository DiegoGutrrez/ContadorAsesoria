using ContadorAsesoria.Model;
using ContadorAsesoria.Services;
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

        private bool _cerrandoSesion;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ConfigurarRegistro();

            if (e.Args.Length > 0 && e.Args[0] == Actualizador.ArgumentoAplicar)
            {
                Actualizador.Aplicar(e.Args);
                Shutdown();
                return;
            }

            DispatcherUnhandledException += App_DispatcherUnhandledException;

            // Las rutas relativas de la configuración ("datos/...") parten siempre de la carpeta del
            // programa, se abra desde donde se abra.
            Directory.SetCurrentDirectory(Archivos.CarpetaAplicacion);

            var ventana = new MainWindow();
            if (ventana.ArranqueCancelado)
                Shutdown();
            else
                ventana.Show();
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
            MessageBox.Show("Se ha producido un error inesperado.\n" + e.Exception.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            _cerrandoSesion = true;
            base.OnSessionEnding(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Si se está apagando el equipo se deja para la próxima vez: la descarga se conserva.
            if (!_cerrandoSesion && Actualizador.VersionPendiente != null)
                Actualizador.LanzarInstalacion(reiniciar: false);

            base.OnExit(e);
            LogManager.Shutdown();
        }
    }
}
