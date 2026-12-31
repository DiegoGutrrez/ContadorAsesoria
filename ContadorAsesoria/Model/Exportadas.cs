using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Registro de las gestiones ya exportadas, en un archivo junto al de resultados. Cada línea es el ID de una
    /// gestión y la fecha en que se exportó por última vez.
    /// </summary>
    public static class Exportadas
    {
        /// <summary>"datos/resultados.txt" → "datos/resultados.exportadas.txt".</summary>
        public static string RutaDe(string resultados) => Path.ChangeExtension(resultados, ".exportadas.txt");

        /// <summary>Cuándo se exportó por última vez la gestión. Null si no se ha exportado.</summary>
        public static DateTime? Fecha(string resultados, Gestion gestion) =>
            Leer(resultados).TryGetValue(gestion.Id, out DateTime fecha) ? fecha : null;

        /// <summary>Las que no se han exportado nunca, en el mismo orden.</summary>
        public static List<Gestion> SinExportar(string resultados, IEnumerable<Gestion> gestiones)
        {
            var registro = Leer(resultados);
            return gestiones.Where(g => !registro.ContainsKey(g.Id)).ToList();
        }

        public static void Anotar(string resultados, IEnumerable<Gestion> gestiones, DateTime fecha)
        {
            var registro = Leer(resultados);
            foreach (var gestion in gestiones)
                registro[gestion.Id] = fecha;
            Escribir(resultados, registro);
        }

        /// <summary>
        /// Una gestión nueva puede llevar el ID de otra que se exportó y se eliminó después. Sin quitarlo del
        /// registro, la nueva no se exportaría nunca.
        /// </summary>
        public static void Olvidar(string resultados, string id)
        {
            var registro = Leer(resultados);
            if (registro.Remove(id))
                Escribir(resultados, registro);
        }

        private static Dictionary<string, DateTime> Leer(string resultados)
        {
            var registro = new Dictionary<string, DateTime>();
            string ruta = RutaDe(resultados);
            if (!File.Exists(ruta))
                return registro;

            foreach (var linea in Archivos.LeerLineas(ruta))
            {
                var partes = linea.Split('\t');
                if (partes.Length == 2 && Gestion.TryParseFecha(partes[1], out DateTime fecha))
                    registro[partes[0]] = fecha;
            }

            return registro;
        }

        private static void Escribir(string resultados, Dictionary<string, DateTime> registro) =>
            Archivos.EscribirLineas(RutaDe(resultados), registro.Select(r => $"{r.Key}\t{Gestion.FormatearFecha(r.Value)}"));
    }
}
