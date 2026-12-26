using ContadorAsesoria.Windows.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace ContadorAsesoria.Model
{
    public class Empresa : ICatalogo
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public string Abreviatura { get; set; }
        public string Nombre { get; set; }
        public string NIF { get; set; }

        public static List<Empresa> CargarEmpresasDesdeArchivo(string rutaArchivo)
        {
            var empresas = new List<Empresa>();
            try
            {
                int i = 1;
                foreach (string linea in QuitarLineasVacias(File.ReadAllLines(rutaArchivo), rutaArchivo))
                {
                    string[] campos = linea.Split('\t');
                    if (campos.Length != 3)
                    {
                        Mensaje.Mostrar("El archivo de empresas tiene un error",
                            $"La línea {i} no tiene 3 campos separados por tabuladores. Las que hay desde ahí no se han cargado.", ruta: rutaArchivo);
                        break;
                    }

                    empresas.Add(new Empresa
                    {
                        Abreviatura = campos[0],
                        Nombre = campos[1],
                        NIF = campos[2]
                    });
                    i++;
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "No se pudo leer el archivo de empresas.");
                Mensaje.Error("No se ha podido leer el archivo de empresas", ex, "El programa se va a cerrar.", "Cerrar");
                Application.Current.Shutdown();
            }

            return empresas;
        }

        public static void GuardarEnArchivo(List<Empresa> empresas, string rutaArchivo) =>
            Archivos.EscribirLineas(rutaArchivo, empresas.Select(x =>
                $"{Archivos.LimpiarCampo(x.Abreviatura)}\t{Archivos.LimpiarCampo(x.Nombre)}\t{Archivos.LimpiarCampo(x.NIF)}"));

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
                Logger.Warn(ex, "No se pudieron quitar las líneas vacías del archivo de empresas.");
            }

            return noVacias;
        }
    }
}
