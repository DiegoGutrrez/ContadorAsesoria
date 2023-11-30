using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ContadorAsesoria.Model
{
    public class Tipo
    {
        public string Abreviatura { get; set; }
        public string Nombre { get; set; }


        public static List<Tipo> CargarTiposDesdeArchivo(string rutaArchivo)
        {
            List<Tipo> tipos = new List<Tipo>();

            try
            {
                string[] lineas = File.ReadAllLines(rutaArchivo);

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
    }
}
