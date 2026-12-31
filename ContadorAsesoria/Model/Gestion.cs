using NLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ContadorAsesoria.Model
{
    public class Gestion
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public const string Cabecera =
            "Usuario\tID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario\tPausas";

        private const string FormatoFecha = "dd-MM-yyyy HH:mm:ss";
        private const int NumeroCampos = 10;

        /// <summary>
        /// Diferencia entre duración y tiempo contado por debajo de la cual se considera
        /// imprecisión del cronómetro y no una pausa.
        /// </summary>
        private static readonly TimeSpan MargenCronometro = TimeSpan.FromSeconds(5);

        public string Id { get; private set; } = string.Empty;
        public string Usuario { get; set; } = string.Empty;
        public Empresa Empresa { get; set; } = new Empresa();
        public Tipo Tipo { get; set; } = new Tipo();
        public string Comentario { get; set; } = string.Empty;
        public bool Cobrar { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string? TiempoTotal { get; set; }

        public List<Pausa> Pausas = new List<Pausa>();

        /// <summary>
        /// Línea tal y como estaba en el archivo. Identifica a la gestión al modificarla o
        /// eliminarla, sin depender de la posición ni del orden en que se muestre.
        /// </summary>
        private string? _lineaOriginal;

        /// <summary>Columnas de pausas que no se entienden: se conservan tal cual.</summary>
        private List<string> _columnasExtra = new List<string>();

        // ------------------------------------------------------------
        //  Conversión línea <-> gestión
        // ------------------------------------------------------------

        public static bool TryParse(string linea, out Gestion gestion)
        {
            gestion = new Gestion();
            var campos = linea.Split('\t');

            if (campos.Length < NumeroCampos
                || !TryParseFecha(campos[6], out DateTime inicio)
                || !TryParseFecha(campos[7], out DateTime fin))
            {
                return false;
            }

            gestion.Usuario = campos[0];
            gestion.Id = campos[1];
            gestion.Empresa = new Empresa { Nombre = campos[2], NIF = campos[3] };
            gestion.Tipo = new Tipo { Nombre = campos[4] };
            gestion.Cobrar = campos[5] == "SI";
            gestion.FechaInicio = inicio;
            gestion.FechaFin = fin;
            gestion.TiempoTotal = campos[8];
            gestion.Comentario = campos[9];
            gestion._lineaOriginal = linea;

            foreach (var campo in campos.Skip(NumeroCampos))
            {
                var extremos = campo.Split(" - ");
                if (extremos.Length == 2
                    && TryParseFecha(extremos[0], out DateTime inicioPausa)
                    && TryParseFecha(extremos[1], out DateTime finPausa))
                {
                    gestion.Pausas.Add(new Pausa { FechaInicio = inicioPausa, FechaFin = finPausa });
                }
                else
                {
                    gestion._columnasExtra.Add(campo);
                }
            }

            return true;
        }

        internal static bool TryParseFecha(string texto, out DateTime fecha) =>
            DateTime.TryParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);

        internal static string FormatearFecha(DateTime fecha) =>
            fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);

        /// <summary>Todos los datos tal y como están en el archivo, en el orden de <see cref="Cabecera"/> y con una pausa por columna.</summary>
        public string[] Campos => Linea.Split('\t');

        /// <summary>La línea que tiene en el archivo, sin los cambios que aún no se han guardado.</summary>
        private string Linea => _lineaOriginal ?? ALinea();

        /// <summary>Si al guardarla cambiaría su línea del archivo.</summary>
        public bool HaCambiado => Linea != ALinea();

        public string ALinea()
        {
            var campos = new List<string>
            {
                Archivos.LimpiarCampo(Usuario),
                Id,
                Archivos.LimpiarCampo(Empresa.Nombre),
                Archivos.LimpiarCampo(Empresa.NIF),
                Archivos.LimpiarCampo(Tipo.Nombre),
                Cobrar ? "SI" : "NO",
                FormatearFecha(FechaInicio),
                FormatearFecha(FechaFin),
                TiempoTotal ?? string.Empty,
                Archivos.LimpiarCampo(Comentario)
            };
            campos.AddRange(Pausas.Select(p => $"{FormatearFecha(p.FechaInicio)} - {FormatearFecha(p.FechaFin)}"));
            campos.AddRange(_columnasExtra);

            return string.Join('\t', campos);
        }

        // ------------------------------------------------------------
        //  Archivo de resultados
        // ------------------------------------------------------------

        /// <summary>
        /// Lee el archivo garantizando que la primera línea es solo la cabecera. Una versión anterior
        /// la creaba sin salto de línea y la primera gestión quedaba pegada a ella (y no se veía).
        /// </summary>
        private static List<string> LeerArchivo(string ruta)
        {
            if (!File.Exists(ruta))
                return new List<string> { Cabecera };

            var lineas = Archivos.LeerLineas(ruta);
            if (lineas.Count == 0)
            {
                lineas.Add(Cabecera);
            }
            else if (lineas[0].Length > Cabecera.Length && lineas[0].StartsWith(Cabecera, StringComparison.Ordinal))
            {
                lineas.Insert(1, lineas[0].Substring(Cabecera.Length));
                lineas[0] = Cabecera;
            }

            return lineas;
        }

        /// <summary>
        /// Devuelve las gestiones en el orden del archivo. Las líneas que no se entienden se devuelven
        /// en <paramref name="ilegibles"/>; siguen en el archivo y ninguna operación las borra.
        /// </summary>
        public static List<Gestion> Leer(string ruta, out List<string> ilegibles)
        {
            var gestiones = new List<Gestion>();
            ilegibles = new List<string>();

            foreach (var linea in LeerArchivo(ruta).Skip(1))
            {
                if (TryParse(linea, out Gestion gestion))
                    gestiones.Add(gestion);
                else
                    ilegibles.Add(linea);
            }

            if (ilegibles.Count > 0)
                Logger.Warn($"{ilegibles.Count} líneas ilegibles en el archivo de resultados.");

            return gestiones;
        }

        /// <summary>Últimas gestiones del archivo, de la más reciente a la más antigua.</summary>
        public static List<Gestion> LeerRecientes(string ruta, int cantidad)
        {
            var recientes = new List<Gestion>();
            var lineas = LeerArchivo(ruta);

            for (int i = lineas.Count - 1; i >= 1 && recientes.Count < cantidad; i--)
            {
                if (TryParse(lineas[i], out Gestion gestion))
                    recientes.Add(gestion);
            }

            return recientes;
        }

        /// <summary>Añade la gestión al final del archivo con un identificador nuevo.</summary>
        public void Agregar(string ruta)
        {
            var lineas = LeerArchivo(ruta);
            Id = SiguienteId(lineas);
            Exportadas.Olvidar(ruta, Id);
            string linea = ALinea();
            lineas.Add(linea);
            Archivos.EscribirLineas(ruta, lineas);
            _lineaOriginal = linea;
        }

        /// <summary>Reemplaza en el archivo únicamente la línea de esta gestión.</summary>
        public void GuardarCambios(string ruta)
        {
            var lineas = LeerArchivo(ruta);
            int indice = BuscarLinea(lineas);
            string linea = ALinea();
            lineas[indice] = linea;
            Archivos.EscribirLineas(ruta, lineas);
            _lineaOriginal = linea;
        }

        /// <summary>Quita del archivo únicamente la línea de esta gestión.</summary>
        public void Eliminar(string ruta)
        {
            var lineas = LeerArchivo(ruta);
            lineas.RemoveAt(BuscarLinea(lineas));
            Archivos.EscribirLineas(ruta, lineas);
        }

        private int BuscarLinea(List<string> lineas)
        {
            int indice = _lineaOriginal == null ? -1 : lineas.IndexOf(_lineaOriginal, 1);
            if (indice < 0)
            {
                throw new InvalidOperationException(
                    "La gestión ya no está en el archivo o ha cambiado desde que se abrió. " +
                    "Vuelva a la lista y ábrala de nuevo.");
            }

            return indice;
        }

        private static string SiguienteId(List<string> lineas)
        {
            int maximo = 0;
            foreach (var linea in lineas.Skip(1))
            {
                var campos = linea.Split('\t', 3);
                if (campos.Length > 1 && int.TryParse(campos[1], out int id) && id > maximo)
                    maximo = id;
            }

            return (maximo + 1).ToString(CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------
        //  Edición y tiempos
        // ------------------------------------------------------------

        /// <summary>Copia que sigue apuntando a la misma línea del archivo.</summary>
        public Gestion CopiarParaEditar()
        {
            var copia = (Gestion)MemberwiseClone();
            copia.Pausas = new List<Pausa>(Pausas);
            return copia;
        }

        /// <summary>Si las fechas y las pausas son las que ya tiene la gestión.</summary>
        public bool TieneEstosTiempos(DateTime inicio, DateTime fin, IReadOnlyList<Pausa> pausas) =>
            inicio == FechaInicio && fin == FechaFin && TieneEstasPausas(pausas);

        private bool TieneEstasPausas(IReadOnlyList<Pausa> pausas) =>
            pausas.Select(p => (p.FechaInicio, p.FechaFin)).SequenceEqual(Pausas.Select(p => (p.FechaInicio, p.FechaFin)));

        /// <summary>Explica qué tienen de incoherente las fechas y las pausas. Null si están bien.</summary>
        public static string? ErrorDeTiempos(DateTime inicio, DateTime fin, IReadOnlyList<Pausa> pausas)
        {
            if (fin < inicio)
                return "La fecha de fin no puede ser anterior a la de inicio.";

            Pausa? anterior = null;
            foreach (var pausa in pausas.OrderBy(p => p.FechaInicio).ThenBy(p => p.FechaFin))
            {
                string texto = $"La pausa de {pausa.FechaInicio:HH:mm:ss} a {pausa.FechaFin:HH:mm:ss}";
                if (pausa.FechaFin < pausa.FechaInicio)
                    return texto + " termina antes de empezar.";
                if (pausa.FechaInicio < inicio || pausa.FechaFin > fin)
                    return texto + " queda fuera de la gestión.";
                if (anterior != null && pausa.FechaInicio < anterior.FechaFin)
                    return texto + " se solapa con otra.";
                anterior = pausa;
            }

            return null;
        }

        /// <summary>
        /// Cambia las fechas y las pausas y recalcula el tiempo. Si no cambia nada, se respeta el
        /// tiempo que midió el cronómetro.
        /// </summary>
        public void CambiarTiempos(DateTime inicio, DateTime fin, IReadOnlyList<Pausa> pausas)
        {
            if (TieneEstosTiempos(inicio, fin, pausas))
                return;

            TimeSpan descuento = TimeSpan.Zero;
            if (pausas.Count > 0)
            {
                foreach (var pausa in pausas)
                {
                    DateTime desde = pausa.FechaInicio > inicio ? pausa.FechaInicio : inicio;
                    DateTime hasta = pausa.FechaFin < fin ? pausa.FechaFin : fin;
                    if (hasta > desde)
                        descuento += hasta - desde;
                }
            }
            else if (Pausas.Count == 0 && ParsearTiempo(TiempoTotal) is TimeSpan contado)
            {
                // Gestiones cuyas pausas borró una versión anterior: la diferencia entre
                // la duración y el tiempo contado es el tiempo que estuvo en pausa.
                descuento = (FechaFin - FechaInicio) - contado;
                if (descuento < MargenCronometro)
                    descuento = TimeSpan.Zero;
            }

            TimeSpan total = (fin - inicio) - descuento;
            FechaInicio = inicio;
            FechaFin = fin;
            Pausas = pausas.ToList();
            TiempoTotal = FormatearTiempo(total > TimeSpan.Zero ? total : TimeSpan.Zero);
        }

        /// <summary>"hh:mm:ss" sin perder los días: 25 horas son "25:00:00".</summary>
        public static string FormatearTiempo(TimeSpan tiempo) =>
            $"{(int)tiempo.TotalHours:00}:{tiempo.Minutes:00}:{tiempo.Seconds:00}";

        /// <summary>TimeSpan.Parse interpreta "25:00:00" como 25 días; aquí son 25 horas.</summary>
        public static TimeSpan? ParsearTiempo(string? texto)
        {
            var partes = (texto ?? string.Empty).Split(':');
            if (partes.Length == 3
                && int.TryParse(partes[0], out int horas)
                && int.TryParse(partes[1], out int minutos)
                && int.TryParse(partes[2], out int segundos))
            {
                return new TimeSpan(horas, minutos, segundos);
            }

            return null;
        }
    }
}
