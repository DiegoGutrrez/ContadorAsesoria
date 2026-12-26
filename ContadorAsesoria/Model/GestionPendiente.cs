using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Copia en disco de una gestión en curso, para no perderla con un cuelgue o un apagón.
    ///
    /// La primera línea es la gestión tal y como quedaría si terminase en el último registro, con el
    /// mismo formato que el archivo de resultados. Si está en pausa, hay una segunda línea con su inicio.
    ///
    /// Mientras la gestión sigue abierta se mantiene bloqueado un archivo ".lock". Windows lo libera
    /// aunque el programa se cuelgue, y así otra ventana del programa no ofrece recuperar una gestión viva.
    /// </summary>
    public sealed class GestionPendiente : IDisposable
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private const string MarcaPausa = "EN PAUSA DESDE\t";

        public static string Carpeta { get; set; } = Path.Combine(Archivos.CarpetaLocal, "en_curso");

        private readonly string _ruta;
        private FileStream? _bloqueo;
        private bool _borrada;

        public Gestion Gestion { get; }
        public TimeSpan Contado { get; private set; }
        public DateTime? EnPausaDesde { get; private set; }
        public DateTime UltimoRegistro { get; private set; }

        private GestionPendiente(string ruta, Gestion gestion)
        {
            _ruta = ruta;
            Gestion = gestion;
        }

        // ------------------------------------------------------------
        //  Mientras la gestión está en curso
        // ------------------------------------------------------------

        public static GestionPendiente Crear(Gestion gestion)
        {
            string nombre = $"{gestion.FechaInicio:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt";
            var pendiente = new GestionPendiente(Path.Combine(Carpeta, nombre), gestion);
            pendiente.Registrar(TimeSpan.Zero, null, gestion.FechaInicio);
            return pendiente;
        }

        /// <summary>
        /// Anota el estado actual. No lanza excepciones: si el disco falla, el cronómetro debe seguir
        /// y se vuelve a intentar en el siguiente registro.
        /// </summary>
        public void Registrar(TimeSpan contado, DateTime? enPausaDesde, DateTime ahora)
        {
            if (_borrada)
                return;

            Contado = contado;
            EnPausaDesde = enPausaDesde;
            UltimoRegistro = ahora;

            try
            {
                var copia = Gestion.CopiarParaEditar();
                copia.FechaFin = ahora;
                copia.TiempoTotal = Gestion.FormatearTiempo(contado);

                var lineas = new List<string> { copia.ALinea() };
                if (enPausaDesde is DateTime inicioPausa)
                    lineas.Add(MarcaPausa + Gestion.FormatearFecha(inicioPausa));

                _bloqueo ??= Bloquear(_ruta);
                Archivos.EscribirLineas(_ruta, lineas);
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "No se pudo registrar la gestión en curso.");
            }
        }

        /// <summary>La gestión ya está guardada o descartada: no hay nada que recuperar.</summary>
        public void Borrar()
        {
            _borrada = true;
            foreach (var ruta in new[] { _ruta + ".tmp", _ruta + ".bak", _ruta })
            {
                try
                {
                    File.Delete(ruta);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Logger.Warn(ex, "No se pudo borrar el registro de la gestión en curso.");
                }
            }

            Dispose();
        }

        /// <summary>Suelta el bloqueo sin borrar nada: se ofrecerá recuperarla en el próximo arranque.</summary>
        public void Dispose()
        {
            _bloqueo?.Dispose();
            _bloqueo = null;
        }

        private static FileStream Bloquear(string ruta)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            return new FileStream(ruta + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }

        // ------------------------------------------------------------
        //  Al volver a abrir el programa
        // ------------------------------------------------------------

        /// <summary>
        /// Gestiones que quedaron a medias, de la más antigua a la más reciente. Quedan bloqueadas
        /// hasta que se llame a <see cref="Borrar"/> o <see cref="Dispose"/>.
        /// </summary>
        public static List<GestionPendiente> BuscarAbandonadas()
        {
            var encontradas = new List<GestionPendiente>();
            if (!Directory.Exists(Carpeta))
                return encontradas;

            // Un apagón durante la escritura puede dejar solo la copia ".bak".
            var rutas = Directory.GetFiles(Carpeta)
                .Select(r => r.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ? r[..^4] : r)
                .Where(r => r.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(r => r, StringComparer.OrdinalIgnoreCase);

            foreach (var ruta in rutas)
            {
                FileStream bloqueo;
                try
                {
                    bloqueo = Bloquear(ruta);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue; // sigue en marcha en otra ventana del programa
                }

                var pendiente = Leer(ruta, ruta) ?? Leer(ruta, ruta + ".bak");
                if (pendiente == null)
                {
                    Logger.Warn("No se entiende el registro de una gestión en curso: " + ruta);
                    bloqueo.Dispose();
                    continue;
                }

                pendiente._bloqueo = bloqueo;
                encontradas.Add(pendiente);
            }

            return encontradas;
        }

        private static GestionPendiente? Leer(string ruta, string origen)
        {
            try
            {
                if (!File.Exists(origen))
                    return null;

                var lineas = Archivos.LeerLineas(origen);
                if (lineas.Count == 0
                    || !Gestion.TryParse(lineas[0], out Gestion gestion)
                    || Gestion.ParsearTiempo(gestion.TiempoTotal) is not TimeSpan contado)
                {
                    return null;
                }

                DateTime? enPausaDesde = null;
                if (lineas.Count > 1)
                {
                    if (!lineas[1].StartsWith(MarcaPausa, StringComparison.Ordinal)
                        || !Gestion.TryParseFecha(lineas[1][MarcaPausa.Length..], out DateTime inicioPausa))
                    {
                        return null;
                    }
                    enPausaDesde = inicioPausa;
                }

                return new GestionPendiente(ruta, gestion)
                {
                    Contado = contado,
                    EnPausaDesde = enPausaDesde,
                    UltimoRegistro = gestion.FechaFin
                };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Logger.Warn(ex, "No se pudo leer el registro de una gestión en curso.");
                return null;
            }
        }

        /// <summary>
        /// Prepara la gestión para seguir contando. El tiempo con el programa cerrado queda como una
        /// pausa; si ya estaba en pausa, sigue en ella.
        /// </summary>
        public void Continuar(DateTime ahora)
        {
            if (EnPausaDesde == null && ahora > UltimoRegistro)
                Gestion.Pausas.Add(new Pausa { FechaInicio = UltimoRegistro, FechaFin = ahora });

            Registrar(Contado, EnPausaDesde, ahora);
        }

        /// <summary>Da la gestión por terminada en el último registro.</summary>
        public Gestion Terminar()
        {
            if (EnPausaDesde is DateTime inicioPausa)
            {
                if (UltimoRegistro > inicioPausa)
                    Gestion.Pausas.Add(new Pausa { FechaInicio = inicioPausa, FechaFin = UltimoRegistro });
                EnPausaDesde = null;
            }

            Gestion.FechaFin = UltimoRegistro;
            Gestion.TiempoTotal = Gestion.FormatearTiempo(Contado);
            return Gestion;
        }
    }
}
