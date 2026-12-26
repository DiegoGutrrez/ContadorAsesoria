using ContadorAsesoria.Model;
using Newtonsoft.Json.Linq;
using NLog;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ContadorAsesoria.Services
{
    /// <summary>
    /// Actualización automática desde las releases públicas de GitHub.
    ///
    /// 1. Consulta la última release y, si es más nueva, descarga su ContadorAsesoria.exe
    ///    en la carpeta local del usuario y comprueba su SHA-256.
    /// 2. Al cerrar la aplicación (o al pulsar "Reiniciar") se lanza el ejecutable nuevo con
    ///    <see cref="ArgumentoAplicar"/>: espera a que termine el antiguo, lo sustituye y, si procede, lo abre.
    ///
    /// Es el propio ejecutable nuevo quien hace el cambio, así que si Windows no permite
    /// ejecutarlo la versión instalada queda intacta. Configuración y datos no se tocan.
    /// </summary>
    public static class Actualizador
    {
        public const string ArgumentoAplicar = "--aplicar-actualizacion";
        public const string NombreEjecutable = "ContadorAsesoria.exe";

        private const string Repositorio = "DiegoGutrrez/ContadorAsesoria";
        private const string UrlUltimaRelease = "https://api.github.com/repos/" + Repositorio + "/releases/latest";
        private const string PrefijoDescargas = "https://github.com/" + Repositorio + "/releases/download/";

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly HttpClient Http = CrearCliente();
        private static readonly SemaphoreSlim Turno = new SemaphoreSlim(1, 1);

        public sealed record Release(Version Version, string Url, string Sha256);

        public enum Resultado { AlDia, Descargada, NoDisponible, Error }

        /// <summary>Versión descargada y comprobada, pendiente de instalar.</summary>
        public static Version? VersionPendiente { get; private set; }

        private static string? _rutaPendiente;

        public static Version VersionActual { get; } =
            Normalizar(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0));

        /// <summary>
        /// Solo se actualiza la versión publicada (un único .exe). Al ejecutar desde Visual Studio
        /// el ensamblado está en un .dll aparte y no se debe sustituir nada.
        /// </summary>
        public static bool PuedeActualizarse { get; } =
            string.IsNullOrEmpty(ObtenerUbicacionEnsamblado());

        [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("SingleFile", "IL3000",
            Justification = "Que devuelva una cadena vacía es justo lo que se quiere detectar.")]
        private static string ObtenerUbicacionEnsamblado() => Assembly.GetExecutingAssembly().Location;

        private static string CarpetaDescargas => Path.Combine(Archivos.CarpetaLocal, "actualizaciones");

        private static HttpClient CrearCliente()
        {
            // La API de GitHub rechaza las peticiones sin User-Agent.
            var cliente = new HttpClient();
            cliente.DefaultRequestHeaders.UserAgent.ParseAdd("ContadorAsesoria-Actualizador");
            return cliente;
        }

        private static Version Normalizar(Version v) => new Version(v.Major, v.Minor, Math.Max(v.Build, 0));

        // ------------------------------------------------------------
        //  Comprobar y descargar
        // ------------------------------------------------------------

        /// <summary>Nunca lanza excepciones: sin conexión, la aplicación debe funcionar igual.</summary>
        public static async Task<Resultado> ComprobarAsync()
        {
            if (!PuedeActualizarse)
                return Resultado.NoDisponible;

            await Turno.WaitAsync();
            try
            {
                using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                string json = await Http.GetStringAsync(UrlUltimaRelease, limite.Token);

                Release? release = LeerRelease(json);
                if (release == null)
                {
                    Logger.Warn("La última release no contiene un ejecutable válido.");
                    return Resultado.Error;
                }

                if (release.Version <= VersionActual)
                {
                    BorrarDescargas();
                    return Resultado.AlDia;
                }

                if (release.Version != VersionPendiente)
                {
                    _rutaPendiente = await DescargarAsync(release);
                    VersionPendiente = release.Version;
                    Logger.Info($"Descargada la versión {release.Version}.");
                }

                return Resultado.Descargada;
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se pudo comprobar o descargar la actualización.");
                return Resultado.Error;
            }
            finally
            {
                Turno.Release();
            }
        }

        /// <summary>
        /// Extrae los datos de la respuesta de GitHub. Devuelve null si falta algo o si la descarga
        /// no apunta a este repositorio.
        /// </summary>
        public static Release? LeerRelease(string json)
        {
            var raiz = JObject.Parse(json);
            string etiqueta = ((string?)raiz["tag_name"] ?? string.Empty).TrimStart('v', 'V');
            if (!Version.TryParse(etiqueta, out Version? version))
                return null;

            var archivo = (raiz["assets"] as JArray)?
                .FirstOrDefault(a => string.Equals((string?)a["name"], NombreEjecutable, StringComparison.OrdinalIgnoreCase));
            string url = (string?)archivo?["browser_download_url"] ?? string.Empty;
            string huella = (string?)archivo?["digest"] ?? string.Empty;

            const string prefijoHuella = "sha256:";
            if (!url.StartsWith(PrefijoDescargas, StringComparison.OrdinalIgnoreCase)
                || !huella.StartsWith(prefijoHuella, StringComparison.OrdinalIgnoreCase)
                || huella.Length != prefijoHuella.Length + 64)
            {
                return null;
            }

            return new Release(Normalizar(version), url, huella.Substring(prefijoHuella.Length));
        }

        private static async Task<string> DescargarAsync(Release release)
        {
            Directory.CreateDirectory(CarpetaDescargas);
            string destino = Path.Combine(CarpetaDescargas, $"ContadorAsesoria-{release.Version}.exe");

            // Puede estar descargada de una sesión anterior en la que no llegó a instalarse.
            if (File.Exists(destino) && await HuellaCorrectaAsync(destino, release.Sha256))
                return destino;

            BorrarDescargas();
            string parcial = destino + ".part";
            using var limite = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            using (var respuesta = await Http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, limite.Token))
            {
                respuesta.EnsureSuccessStatusCode();
                using var archivo = new FileStream(parcial, FileMode.Create, FileAccess.Write, FileShare.None);
                await respuesta.Content.CopyToAsync(archivo, limite.Token);
            }

            if (!await HuellaCorrectaAsync(parcial, release.Sha256))
            {
                File.Delete(parcial);
                throw new InvalidDataException("La descarga está incompleta o dañada (SHA-256 no coincide).");
            }

            File.Move(parcial, destino, overwrite: true);
            return destino;
        }

        public static async Task<bool> HuellaCorrectaAsync(string ruta, string sha256)
        {
            using var stream = File.OpenRead(ruta);
            byte[] huella = await SHA256.HashDataAsync(stream);
            return string.Equals(Convert.ToHexString(huella), sha256, StringComparison.OrdinalIgnoreCase);
        }

        private static void BorrarDescargas()
        {
            if (!Directory.Exists(CarpetaDescargas))
                return;

            foreach (var archivo in Directory.GetFiles(CarpetaDescargas, "ContadorAsesoria-*"))
            {
                try { File.Delete(archivo); }
                catch (Exception ex) { Logger.Debug(ex, "No se pudo borrar una descarga antigua."); }
            }
        }

        // ------------------------------------------------------------
        //  Instalar
        // ------------------------------------------------------------

        /// <summary>
        /// Lanza el ejecutable nuevo para que sustituya a este en cuanto termine el proceso.
        /// Hay que cerrar la aplicación justo después. Devuelve false si Windows no permite ejecutarlo.
        /// </summary>
        public static bool LanzarInstalacion(bool reiniciar)
        {
            if (_rutaPendiente == null || Environment.ProcessPath == null)
                return false;

            try
            {
                var inicio = new ProcessStartInfo(_rutaPendiente) { UseShellExecute = false };
                inicio.ArgumentList.Add(ArgumentoAplicar);
                inicio.ArgumentList.Add(Environment.ProcessId.ToString());
                inicio.ArgumentList.Add(Environment.ProcessPath);
                inicio.ArgumentList.Add(reiniciar ? "1" : "0");
                using var proceso = Process.Start(inicio);

                _rutaPendiente = null;
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudo lanzar la actualización.");
                return false;
            }
        }

        /// <summary>
        /// Se ejecuta en el proceso del ejecutable nuevo. Argumentos: id del proceso antiguo,
        /// ruta que hay que sustituir y "1" si después hay que abrir la aplicación.
        /// </summary>
        public static void Aplicar(string[] args)
        {
            if (args.Length != 4 || !int.TryParse(args[1], out int idProceso) || Environment.ProcessPath == null)
                return;

            string instalado = args[2];
            EsperarFin(idProceso);

            try
            {
                Sustituir(Environment.ProcessPath, instalado);
                Logger.Info($"Instalada la versión {VersionActual}.");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudo sustituir el ejecutable. Se mantiene la versión anterior.");
                MessageBox.Show(
                    "No se ha podido instalar la versión nueva; se mantiene la anterior.\n" + ex.Message +
                    "\n\nCompruebe que tiene permiso de escritura en:\n" + Path.GetDirectoryName(instalado),
                    "Actualización", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            if (args[3] == "1" && File.Exists(instalado))
            {
                Process.Start(new ProcessStartInfo(instalado)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(instalado) ?? string.Empty
                })?.Dispose();
            }
        }

        private static void EsperarFin(int idProceso)
        {
            try
            {
                using var antiguo = Process.GetProcessById(idProceso);
                antiguo.WaitForExit(30_000);
            }
            catch (ArgumentException)
            {
                // Ya había terminado.
            }
        }

        /// <summary>
        /// Copia primero junto al destino y después intercambia con dos cambios de nombre. La versión
        /// anterior queda como ".anterior" y se restaura si el segundo cambio falla.
        /// </summary>
        public static void Sustituir(string nuevo, string instalado)
        {
            string preparado = instalado + ".nuevo";
            string anterior = instalado + ".anterior";
            File.Copy(nuevo, preparado, overwrite: true);

            // El antivirus o Windows pueden retener el ejecutable un momento tras cerrarse.
            for (int intento = 1; ; intento++)
            {
                try
                {
                    File.Move(instalado, anterior, overwrite: true);
                    break;
                }
                catch (Exception ex) when (intento < 10 && (ex is IOException || ex is UnauthorizedAccessException))
                {
                    Thread.Sleep(500);
                }
            }

            try
            {
                File.Move(preparado, instalado);
            }
            catch
            {
                File.Move(anterior, instalado);
                throw;
            }
        }
    }
}
