using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace ContadorAsesoria.Model
{
    public class Tipo : ICatalogo
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public string Abreviatura { get; set; }
        public string Nombre { get; set; }

        public static List<Tipo> CargarTiposDesdeArchivo(string rutaArchivo)
        {
            var tipos = new List<Tipo>();
            try
            {
                int i = 1;
                foreach (string linea in QuitarLineasVacias(File.ReadAllLines(rutaArchivo), rutaArchivo))
                {
                    string[] campos = linea.Split('\t');
                    if (campos.Length != 2)
                    {
                        Mensaje.Mostrar("El archivo de tipos tiene un error",
                            $"La línea {i} no tiene 2 campos separados por tabuladores. Los que hay desde ahí no se han cargado.", ruta: rutaArchivo);
                        break;
                    }

                    tipos.Add(new Tipo
                    {
                        Abreviatura = campos[0],
                        Nombre = campos[1]
                    });
                    i++;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudo leer el archivo de tipos.");
                Mensaje.Error("No se ha podido leer el archivo de tipos", ex, "El programa se va a cerrar.", "Cerrar");
                Application.Current.Shutdown();
            }

            return tipos;
        }

        public static void GuardarEnArchivo(List<Tipo> tipos, string rutaArchivo) =>
            Archivos.EscribirLineas(rutaArchivo, tipos.Select(x =>
                $"{Archivos.LimpiarCampo(x.Abreviatura)}\t{Archivos.LimpiarCampo(x.Nombre)}"));

        private static List<string> QuitarLineasVacias(string[] lineas, string rutaArchivo)
        {
            var noVacias = lineas.Where(l => l.Length > 0).ToList();
            try
            {
                if (noVacias.Count < lineas.Length)
                    File.WriteAllLines(rutaArchivo, noVacias);
            }
            catch (Exception ex)
            {
                // Se quitarán en otra ocasión: para leer el archivo no estorban.
                Logger.Warn(ex, "No se pudieron quitar las líneas vacías del archivo de tipos.");
            }

            return noVacias;
        }
    }
}
