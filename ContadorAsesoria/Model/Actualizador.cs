using Newtonsoft.Json.Linq;
using NLog;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Busca versiones nuevas en las releases públicas de GitHub. Descarga el instalador en segundo plano y
    /// comprueba su SHA-256; solo se ejecuta cuando el usuario lo pide. Es el mismo instalador que se usa la
    /// primera vez: cambia los archivos del programa y no toca ni la configuración ni los datos.
    /// </summary>
    public static class Actualizador
    {
        /// <summary>El nombre que le pone publicar.ps1.</summary>
        public const string NombreInstalador = "ContadorAsesoria-Instalador.exe";

        private const string Repositorio = "DiegoGutrrez/ContadorAsesoria";
        private const string UrlUltimaRelease = "https://api.github.com/repos/" + Repositorio + "/releases/latest";
        private const string PrefijoDescargas = "https://github.com/" + Repositorio + "/releases/download/";

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly SemaphoreSlim Turno = new(1, 1);

        public sealed record Release(Version Version, string Url, string Sha256);

        public enum Resultado { AlDia, Descargada, Error }

        /// <summary>Las pruebas ponen aquí uno que no sale a Internet.</summary>
        public static HttpClient Http { get; set; } = CrearCliente();

        public static string Carpeta { get; set; } = Path.Combine(Archivos.CarpetaLocal, "actualizaciones");

        /// <summary>
        /// Solo se actualiza lo que puso el instalador, que deja su desinstalador al lado. Una carpeta copiada a
        /// mano o la de desarrollo se quedan como están.
        /// </summary>
        public static bool Instalado { get; set; } = File.Exists(Path.Combine(Archivos.CarpetaAplicacion, "unins000.exe"));

        public static Version VersionActual { get; } = Normalizar(typeof(Actualizador).Assembly.GetName().Version!);

        /// <summary>Versión descargada y comprobada, a falta de instalarla.</summary>
        public static Version? VersionPendiente { get; private set; }

        private static string RutaInstalador(Version version) => Path.Combine(Carpeta, $"Instalador-{version}.exe");

        private static HttpClient CrearCliente()
        {
            // La API de GitHub rechaza las peticiones sin User-Agent.
            var cliente = new HttpClient();
            cliente.DefaultRequestHeaders.UserAgent.ParseAdd("ContadorAsesoria-Actualizador");
            return cliente;
        }

        /// <summary>Para comparar 1.5 con 1.5.0.0: sin esto, la segunda sería más nueva.</summary>
        private static Version Normalizar(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

        // ------------------------------------------------------------
        //  Buscar y descargar
        // ------------------------------------------------------------

        /// <summary>Nunca lanza excepciones: sin conexión, el programa funciona igual.</summary>
        public static async Task<Resultado> ComprobarAsync()
        {
            await Turno.WaitAsync();
            try
            {
                using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                var release = LeerRelease(await Http.GetStringAsync(UrlUltimaRelease, limite.Token));
                if (release == null)
                {
                    Logger.Warn("La última release no tiene un instalador válido.");
                    return Resultado.Error;
                }

                if (release.Version <= VersionActual)
                {
                    VersionPendiente = null;
                    BorrarDescargas();
                    return Resultado.AlDia;
                }

                await DescargarAsync(release);
                VersionPendiente = release.Version;
                return Resultado.Descargada;
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se ha podido buscar o descargar la versión nueva.");
                return Resultado.Error;
            }
            finally
            {
                Turno.Release();
            }
        }

        /// <summary>
        /// Lee la respuesta de GitHub. Devuelve null si falta algo o si la descarga no es de este repositorio.
        /// </summary>
        public static Release? LeerRelease(string json)
        {
            var raiz = JObject.Parse(json);
            if (!Version.TryParse(((string?)raiz["tag_name"] ?? "").TrimStart('v'), out var version))
                return null;

            var archivo = (raiz["assets"] as JArray)?.FirstOrDefault(a => (string?)a["name"] == NombreInstalador);
            string url = (string?)archivo?["browser_download_url"] ?? "";
            string huella = (string?)archivo?["digest"] ?? "";

            const string prefijoHuella = "sha256:";
            if (!url.StartsWith(PrefijoDescargas) || !huella.StartsWith(prefijoHuella) || huella.Length != prefijoHuella.Length + 64)
                return null;

            return new Release(Normalizar(version), url, huella[prefijoHuella.Length..]);
        }

        private static async Task DescargarAsync(Release release)
        {
            string destino = RutaInstalador(release.Version);

            // Puede estar ya, de una vez anterior en la que no se instaló.
            if (File.Exists(destino) && await HuellaCorrectaAsync(destino, release.Sha256))
                return;

            BorrarDescargas();
            Directory.CreateDirectory(Carpeta);
            string parcial = destino + ".part";
            using var limite = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            using (var respuesta = await Http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, limite.Token))
            {
                respuesta.EnsureSuccessStatusCode();
                using var archivo = File.Create(parcial);
                await respuesta.Content.CopyToAsync(archivo, limite.Token);
            }

            if (!await HuellaCorrectaAsync(parcial, release.Sha256))
            {
                File.Delete(parcial);
                throw new InvalidDataException("La descarga está incompleta o dañada: el SHA-256 no coincide.");
            }

            File.Move(parcial, destino, overwrite: true);
            Logger.Info($"Descargada la versión {release.Version}.");
        }

        private static async Task<bool> HuellaCorrectaAsync(string ruta, string sha256)
        {
            using var stream = File.OpenRead(ruta);
            return Convert.ToHexString(await SHA256.HashDataAsync(stream)).Equals(sha256, StringComparison.OrdinalIgnoreCase);
        }

        private static void BorrarDescargas()
        {
            if (!Directory.Exists(Carpeta))
                return;

            foreach (var archivo in Directory.GetFiles(Carpeta, "Instalador-*"))
            {
                // Recién actualizado, el instalador puede seguir cerrándose: se borra la próxima vez.
                try { File.Delete(archivo); }
                catch (Exception ex) { Logger.Info("No se ha podido borrar una descarga anterior: " + ex.Message); }
            }
        }

        // ------------------------------------------------------------
        //  Instalar
        // ------------------------------------------------------------

        /// <summary>
        /// Abre el instalador descargado. Hay que cerrar el programa justo después: el instalador espera a que
        /// termine, cambia los archivos y lo vuelve a abrir. Lanza una excepción si Windows no deja ejecutarlo.
        /// </summary>
        public static void Instalar()
        {
            var inicio = new ProcessStartInfo(RutaInstalador(VersionPendiente!)) { UseShellExecute = false };
            inicio.ArgumentList.Add("/SILENT"); // sin preguntas, pero se ve el progreso
            inicio.ArgumentList.Add("/NORESTART");
            inicio.ArgumentList.Add("/DIR=" + Path.TrimEndingDirectorySeparator(Archivos.CarpetaAplicacion));
            Process.Start(inicio)?.Dispose();
            Logger.Info($"Instalando la versión {VersionPendiente}.");
        }

        /// <summary>El instalador cerraría también la otra ventana, que puede tener una gestión en curso.</summary>
        public static bool AbiertoDosVeces()
        {
            using var este = Process.GetCurrentProcess();
            foreach (var otro in Process.GetProcessesByName(este.ProcessName))
            {
                using (otro)
                {
                    try
                    {
                        if (otro.Id != este.Id && otro.MainModule?.FileName == Environment.ProcessPath)
                            return true;
                    }
                    catch (Exception)
                    {
                        // De otro usuario, o se acaba de cerrar.
                    }
                }
            }

            return false;
        }
    }
}
