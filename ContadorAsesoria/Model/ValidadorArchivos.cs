using System;
using System.IO;
using System.Linq;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Comprueba que los archivos de datos tienen el formato esperado, sin modificarlos.
    /// Devuelve la explicación del problema, o null si el archivo es válido. Uno vacío lo es.
    /// </summary>
    public static class ValidadorArchivos
    {
        public static string? ErrorEmpresas(string ruta) => ErrorCampos(ruta, 3, "empresas");

        public static string? ErrorTipos(string ruta) => ErrorCampos(ruta, 2, "tipos");

        /// <summary>Basta la cabecera o alguna gestión: las líneas ilegibles sueltas se conservan y no estorban.</summary>
        public static string? ErrorResultados(string ruta)
        {
            var lineas = Archivos.LeerLineas(ruta);
            bool valido = lineas.Count == 0
                || lineas[0].StartsWith(Gestion.Cabecera, StringComparison.Ordinal)
                || lineas.Any(l => Gestion.TryParse(l, out _));

            return valido ? null : "El archivo de resultados no contiene gestiones.";
        }

        private static string? ErrorCampos(string ruta, int numeroCampos, string nombre)
        {
            var lineas = Archivos.LeerLineas(ruta, conVacias: true);
            for (int i = 0; i < lineas.Count; i++)
            {
                if (lineas[i].Length == 0)
                    continue;

                var campos = lineas[i].Split('\t');
                if (campos.Length != numeroCampos)
                    return $"La línea {i + 1} del archivo de {nombre} no tiene {numeroCampos} campos separados por tabuladores.";

                if (campos.Any(string.IsNullOrWhiteSpace))
                    return $"En la línea {i + 1} del archivo de {nombre} hay un campo vacío.";
            }

            return null;
        }

        public static bool MismoArchivo(string una, string otra) =>
            string.Equals(Path.GetFullPath(una), Path.GetFullPath(otra), StringComparison.OrdinalIgnoreCase);
    }
}
