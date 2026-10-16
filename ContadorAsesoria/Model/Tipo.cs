using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ContadorAsesoria.Model
{
    public class Tipo
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();




        public string Abreviatura { get; set; }
        public string Nombre { get; set; }



        public bool GuardarEnArchivo(string rutaArchivo)
        {
            try
            {
                DataStore.EnsureFileExists(rutaArchivo);
                int res = ComprobarRepetido(rutaArchivo);

                if (res == -1)
                    return false;
                else if (res == 1)
                {
                    MessageBox.Show("La abreviatura está repetida.");
                    return false;
                }
                else if (res == 2)
                {
                    MessageBox.Show("El nombre está repetido.");
                    return false;
                }


                Stopwatch stp = new Stopwatch();
                stp.Start();
                var tipos = CargarTiposDesdeArchivo(rutaArchivo);
                tipos.Add(this);
                // Aprovechar para guardar las empresas ordenadas por nombre
                //List<Tipo> tipo = tipos.OrderBy(x => x.Nombre).ToList();


                Debug.WriteLine("\t" + stp.ElapsedMilliseconds);
                //emp.Reverse();
                //Debug.WriteLine("\t" + stp.ElapsedMilliseconds);

                GuardarEnArchivo(tipos, rutaArchivo);

                Debug.WriteLine("\t" + stp.ElapsedMilliseconds);

                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("GuardarEnArchivo empresa: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar el tipo.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }


        /// <summary>
        /// Comprueba si hay algún campo del tipo que es igual en el archivo.
        /// </summary>
        /// <param name="rutaArchivo"></param>
        /// <returns>
        /// 0 si no está repetido,
        /// 1 si está repetida la abreviatura,
        /// 2 si está repetido el nombre,
        /// -1 si hay un error
        /// </returns>
        public int ComprobarRepetido(string rutaArchivo)
        {
            try
            {
                var tipos = CargarTiposDesdeArchivo(rutaArchivo);

                foreach (var t in tipos)
                {
                    if (Abreviatura.Equals(t.Abreviatura))
                        return 1;

                    if (Nombre.ToLower().Equals(t.Nombre.ToLower()))
                        return 2;
                }

                return 0;
            }
            catch (Exception ex)
            {
                Logger.Error("ComprobarRepetido tipo: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al comprobar si un tipo está repetidao\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return -1;
            }
        }


        public static void GuardarEnArchivo(List<Tipo> tipos, string rutaArchivo)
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
                    foreach (var t in tipos)
                    {
                        writer.WriteLine($"{t.Abreviatura}\t{t.Nombre}");

                        identificador++;
                    }
                    Debug.WriteLine("\t\t" + stp.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("GuardarEnArchivo tipo (2): " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar los tipos.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                Logger.Error("ComprobarLineasVacias tipos: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al comprobar si hay líneas vacías en el archivo de tipos.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }



        public static List<Tipo> CargarTiposDesdeArchivo(string rutaArchivo)
        {
            List<Tipo> tipos = new List<Tipo>();

            try
            {
                string[] lineas = File.ReadAllLines(rutaArchivo);

                var lineasComprobadas = ComprobarLineasVacias(lineas, rutaArchivo);

                int i = 1;
                foreach (var linea in lineas)
                {
                    string[] atributos = linea.Split('\t');

                    if(atributos.Length > 2)
                    {
                        MessageBox.Show($"Error al cargar los tipos desde el archivo: En la línea {i} hay más de 2 campos.", "Error", MessageBoxButton.OK);
                        break;
                    }
                    if (atributos.Length < 2)
                    {
                        MessageBox.Show($"Error al cargar los tipos desde el archivo: En la línea {i} hay menos de 2 campos.", "Error", MessageBoxButton.OK);
                        break;
                    }
                    else
                    {
                        tipos.Add(new Tipo
                        {
                            Abreviatura = atributos[0],
                            Nombre = atributos[1]
                        });
                    }
                    
                    i++;
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar los tipos desde el archivo: {ex.Message}", "Error", MessageBoxButton.OK);
                Console.WriteLine($"Error al cargar los tipos desde el archivo: {ex.Message}");
                Application.Current.Shutdown();
            }

            return tipos;
        }


        public static Tipo BuscarTipoPorAbreviatura(string abreviatura)
        {

            foreach (var tipo in Global.TiposGlobal)
            {
                if (tipo.Abreviatura.ToLower().Equals(abreviatura.ToLower()))
                    return tipo;
            }

            return null;
        }


    }
}
