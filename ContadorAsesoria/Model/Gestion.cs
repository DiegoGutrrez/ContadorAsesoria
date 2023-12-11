using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Shapes;

namespace ContadorAsesoria.Model
{
    public class Gestion
    {
        public Empresa Empresa { get; set; }
        public Tipo Tipo { get; set; }
        public string Comentario { get; set; }
        public bool Cobrar { get; set; }
        public DateTime FechaInicio{ get; set; }
        public DateTime FechaFin { get; set; }
        public string? TiempoTotal { get; set; }

        public List<Pausa> Pausas = new List<Pausa>();

        public void GuardarEnArchivo(string rutaArchivo)
        {
            string identificador = "1";

            if (!File.Exists(rutaArchivo))
            {
                using (StreamWriter writer = new StreamWriter(rutaArchivo))
                {
                    writer.WriteLine($"ID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario\tPausas");
                }
            }
            else
            {
                identificador = ObtenerIdentificador(rutaArchivo);
            }


            using (StreamWriter writer = new StreamWriter(rutaArchivo, true))
            {
                string linea = $"{identificador}\t{Empresa.Nombre}\t{Empresa.NIF}\t{Tipo.Nombre}";
                if (Cobrar)
                    linea += $"\tSI";
                else
                    linea += $"\tNO";

                linea += $"\t{FechaInicio.ToString("dd-MM-yyyy HH:mm:ss")}\t{FechaFin.ToString("dd-MM-yyyy HH:mm:ss")}\t{TiempoTotal}\t{Comentario}";

                foreach (var pausa in Pausas)
                    linea += $"\t{pausa.FechaInicio.ToString("dd-MM-yyyy HH:mm:ss")} - {pausa.FechaFin.ToString("dd-MM-yyyy HH:mm:ss")}";

                writer.WriteLine(linea);
            }
        }

        public static void GuardarEnArchivo(List<Gestion> gestiones, string rutaArchivo)
        {
            using (StreamWriter writer = new StreamWriter(rutaArchivo))
            {
                writer.WriteLine($"ID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario\tPausas");
            }
            int identificador = 1;
            foreach (var g in gestiones)
            {
                using (StreamWriter writer = new StreamWriter(rutaArchivo, true))
                {
                    string linea = $"{identificador}\t{g.Empresa.Nombre}\t{g.Empresa.NIF}\t{g.Tipo.Nombre}";
                    if (g.Cobrar)
                        linea += $"\tSI";
                    else
                        linea += $"\tNO";

                    linea += $"\t{g.FechaInicio.ToString("dd-MM-yyyy HH:mm:ss")}\t{g.FechaFin.ToString("dd-MM-yyyy HH:mm:ss")}\t{g.TiempoTotal}\t{g.Comentario}";

                    foreach (var pausa in g.Pausas)
                        linea += $"\t{pausa.FechaInicio.ToString("dd-MM-yyyy HH:mm:ss")} - {pausa.FechaFin.ToString("dd-MM-yyyy HH:mm:ss")}";

                    writer.WriteLine(linea);
                }
                identificador++;
            }

            
        }

        public static string ObtenerIdentificador(string rutaArchivo)
        {
            long milisegundos = DateTime.Now.Ticks / TimeSpan.TicksPerMillisecond;
            Debug.WriteLine("Buscando id... " + milisegundos);

            var lastLine = File.ReadLines(rutaArchivo).Last();

            string maxId = lastLine.Split('\t')[0];

            Int16 maxIdInt;
            Int16.TryParse(maxId, out maxIdInt);

            maxIdInt++;



            milisegundos = DateTime.Now.Ticks / TimeSpan.TicksPerMillisecond;
            Debug.WriteLine("Obtenido identificador" + milisegundos);

            return maxIdInt.ToString();
        }
    }


    
}
