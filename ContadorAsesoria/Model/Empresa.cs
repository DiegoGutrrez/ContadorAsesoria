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

                foreach (var linea in lineas)
                {
                    string[] atributos = linea.Split('\t');

                    empresas.Add(new Empresa
                    {
                        Abreviatura = atributos[0],
                        Nombre = atributos[1],
                        NIF = atributos[2]
                    });
                }
                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar empresas desde el archivo: {ex.Message}", "Error", MessageBoxButton.OK);
                Console.WriteLine($"Error al cargar empresas desde el archivo: {ex.Message}");
                Application.Current.Shutdown();
            }

            return empresas;
        }
    }
}
