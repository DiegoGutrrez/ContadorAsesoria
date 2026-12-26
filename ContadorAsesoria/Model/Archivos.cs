using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Lectura y escritura de los archivos de datos (texto separado por tabuladores).
    /// </summary>
    public static class Archivos
    {
        /// <summary>Carpeta del ejecutable. No depende del directorio de trabajo actual.</summary>
        public static string CarpetaAplicacion => AppContext.BaseDirectory;

        public static string RutaConfiguracion => Path.Combine(CarpetaAplicacion, "appsettings.json");

        /// <summary>Carpeta para registros, descargas y gestiones rescatadas.</summary>
        public static string CarpetaLocal => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ContadorAsesoria");

        /// <summary>
        /// Lee las líneas, sin las vacías salvo que se pidan. Admite que otro programa tenga el archivo abierto.
        /// </summary>
        public static List<string> LeerLineas(string ruta, bool conVacias = false)
        {
            var lineas = new List<string>();
            using var stream = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var lector = new StreamReader(stream, Encoding.UTF8);
            while (lector.ReadLine() is string linea)
            {
                if (conVacias || linea.Length > 0)
                    lineas.Add(linea);
            }

            return lineas;
        }

        /// <summary>
        /// Sustituye el archivo completo de una sola vez: escribe en un temporal y lo intercambia,
        /// de modo que un fallo a mitad nunca deja el archivo truncado. La versión anterior queda en ".bak".
        /// </summary>
        public static void EscribirLineas(string ruta, IEnumerable<string> lineas)
        {
            string destino = Path.GetFullPath(ruta);
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            string temporal = destino + ".tmp";

            try
            {
                using (var stream = new FileStream(temporal, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var escritor = new StreamWriter(stream, new UTF8Encoding(true)))
                {
                    foreach (var linea in lineas)
                        escritor.WriteLine(linea);

                    escritor.Flush();
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(destino))
                    File.Replace(temporal, destino, destino + ".bak", ignoreMetadataErrors: true);
                else
                    File.Move(temporal, destino);
            }
            catch
            {
                try { File.Delete(temporal); } catch (Exception) { /* se conserva el error original */ }
                throw;
            }
        }

        /// <summary>
        /// Un tabulador o un salto de línea dentro de un campo rompería el formato del archivo.
        /// </summary>
        public static string LimpiarCampo(string? texto)
        {
            return (texto ?? string.Empty)
                .Replace("\r\n", " ")
                .Replace('\t', ' ')
                .Replace('\r', ' ')
                .Replace('\n', ' ');
        }
    }
}
