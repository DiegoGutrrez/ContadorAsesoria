using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static ContadorAsesoria.Views.Gestiones.Gestiones;

namespace ContadorAsesoria.Model
{
    public class Empresa
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();


        public string Abreviatura { get; set; }
        public string Nombre { get; set; }
        public string NIF { get; set; }




        public static List<Empresa> CargarEmpresasDesdeArchivo(string rutaArchivo)
        {
            List<Empresa> empresas = new List<Empresa>();

            try
            {
                string[] lineas = File.ReadAllLines(rutaArchivo);

                var lineasComprobadas = ComprobarLineasVacias(lineas, rutaArchivo);

                int i = 1;
                foreach (var linea in lineasComprobadas)
                {
                    string[] atributos = linea.Split('\t');

                    if (atributos.Length > 3)
                    {
                        MessageBox.Show($"Error al cargar las empresas desde el archivo: En la línea {i} hay más de 3 campos.", "Error", MessageBoxButton.OK);
                        break;
                    }
                    if (atributos.Length < 3)
                    {
                        MessageBox.Show($"Error al cargar las empresas desde el archivo: En la línea {i} hay menos de 3 campos.", "Error", MessageBoxButton.OK);
                        break;
                    }
                    else
                    {
                        empresas.Add(new Empresa
                        {
                            Abreviatura = atributos[0],
                            Nombre = atributos[1],
                            NIF = atributos[2]
                        });
                    }

                    i++;
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar las empresas desde el archivo: {ex.Message}", "Error", MessageBoxButton.OK);
                Console.WriteLine($"Error al cargar las empresas desde el archivo: {ex.Message}");
                Application.Current.Shutdown();
            }

            return empresas;
        }

        public bool GuardarEnArchivo(string rutaArchivo)
        {
            try
            {
                DataStore.EnsureFileExists(rutaArchivo);
                int res = ComprobarRepetida(rutaArchivo);

                if(res == -1)
                    return false;
                else if(res == 1)
                {
                    MessageBox.Show("La abreviatura está repetida.");
                    return false;
                }
                else if (res == 2)
                {
                    MessageBox.Show("El nombre está repetido.");
                    return false;
                }
                else if (res == 3)
                {
                    MessageBox.Show("El NIF está repetido.");
                    return false;
                }

                Stopwatch stp = new Stopwatch();
                stp.Start();
                var empresas = CargarEmpresasDesdeArchivo(rutaArchivo);
                empresas.Add(this);
                // Aprovechar para guardar las empresas ordenadas por nombre
                List<Empresa> emp = empresas.OrderBy(x => x.Nombre).ToList();
                Debug.WriteLine("\t" + stp.ElapsedMilliseconds);
                //emp.Reverse();
                Debug.WriteLine("\t" + stp.ElapsedMilliseconds);

                GuardarEnArchivo(emp, rutaArchivo);

                Debug.WriteLine("\t" + stp.ElapsedMilliseconds);

                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("GuardarEnArchivo empresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar la empresa.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }



        public static void GuardarEnArchivo(List<Empresa> empresas, string rutaArchivo)
        {
            try
            {
                DataStore.EnsureFileExists(rutaArchivo);
                int identificador = 1;
                Stopwatch stp = new Stopwatch();
                stp.Start();
                File.WriteAllText(rutaArchivo, string.Empty);
                using (StreamWriter writer = new StreamWriter(rutaArchivo, true))
                {
                    foreach (var e in empresas)
                    {
                        
                    
                        writer.WriteLine($"{e.Abreviatura}\t{e.Nombre}\t{e.NIF}");
                    
                        
                        identificador++;
                    }
                    Debug.WriteLine("\t\t" + stp.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("GuardarEnArchivo empresa (2): " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar las empresas.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Comprueba si hay algún campo de la empresa que es igual en el archivo.
        /// </summary>
        /// <param name="rutaArchivo"></param>
        /// <returns>
        /// 0 si no está repetido,
        /// 1 si está repetida la abreviatura,
        /// 2 si está repetido el nombre,
        /// 3 si está repetido el NIF,
        /// -1 si hay un error
        /// </returns>
        public int ComprobarRepetida(string rutaArchivo)
        {
            try
            {
                

                var empresas = CargarEmpresasDesdeArchivo(rutaArchivo);

                foreach(var e in empresas)
                {
                    if (Abreviatura.Equals(e.Abreviatura))
                        return 1;

                    if (Nombre.ToLower().Equals(e.Nombre.ToLower()))
                        return 2;

                    if (NIF.Equals(e.NIF))
                        return 3;
                }

                
                return 0;
            }
            catch (Exception ex)
            {
                Logger.Error("ComprobarRepetida empresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al comprobar si una empresa está repetida.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return -1;
            }
        }


        private static List<string> ComprobarLineasVacias(string[] lineas, string rutaArchivo)
        {
            bool lineaVaciaEncontrada = false;
            try
            {
                List<string> lineasNoVacias = new List<string>();
                foreach (string linea in lineas)
                {
                    if (string.IsNullOrEmpty(linea))
                    {
                        lineaVaciaEncontrada = true;
                    }
                    else
                    {
                        lineasNoVacias.Add(linea);
                    }
                }

                if (lineaVaciaEncontrada)
                    File.WriteAllLines(rutaArchivo, lineasNoVacias.ToArray());

                return lineasNoVacias;
            }
            catch (Exception ex)
            {
                Logger.Error("ComprobarLineasVacias empresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al comprobar si hay líneas vacías en el archivo de empresas.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }
    }
}
