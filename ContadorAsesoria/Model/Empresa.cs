using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ContadorAsesoria.Model
{
    public class Empresa
    {
        public string Abreviatura { get; set; }
        public string Nombre { get; set; }
        public string NIF { get; set; }




        public static List<Empresa> CargarEmpresasDesdeArchivo(string rutaArchivo)
        {
            List<Empresa> empresas = new List<Empresa>();

            try
            {
                string[] lineas = File.ReadAllLines(rutaArchivo);

                int i = 1;
                foreach (var linea in lineas)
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
    }
}
