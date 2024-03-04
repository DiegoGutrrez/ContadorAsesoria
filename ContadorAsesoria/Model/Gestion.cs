using ContadorAsesoria.Views.Gestiones;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Shapes;
using static System.Windows.Forms.LinkLabel;

namespace ContadorAsesoria.Model
{

    public class Gestion
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        public string Usuario { get; set; }
        public Empresa Empresa { get; set; }
        public Tipo Tipo { get; set; }
        public string Comentario { get; set; }
        public bool Cobrar { get; set; }
        public DateTime FechaInicio{ get; set; }
        public DateTime FechaFin { get; set; }
        public string? TiempoTotal { get; set; }

        public List<Pausa> Pausas = new List<Pausa>();

        public bool GuardarEnArchivo(string rutaArchivo)
        {
            //Logger.Info("Guardando en "+rutaArchivo);
            try
            {
                string identificador = "1";

                if (!File.Exists(rutaArchivo))
                {
                    using (StreamWriter writer = new StreamWriter(rutaArchivo, false, Encoding.UTF8))
                    {
                        writer.WriteLine($"Usuario\tID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario\tPausas");
                    }
                }
                else
                {
                    identificador = ObtenerIdentificador(rutaArchivo);
                    if (identificador == String.Empty)
                        return false;
                }


                using (StreamWriter writer = new StreamWriter(rutaArchivo, true, Encoding.UTF8))
                {
                    string linea = $"{Usuario}\t{identificador}\t{Empresa.Nombre}\t{Empresa.NIF}\t{Tipo.Nombre}";
                    if (Cobrar)
                        linea += $"\tSI";
                    else
                        linea += $"\tNO";

                    linea += $"\t{FechaInicio.ToString("dd-MM-yyyy HH:mm:ss")}\t{FechaFin.ToString("dd-MM-yyyy HH:mm:ss")}\t{TiempoTotal}\t{Comentario}";

                    foreach (var pausa in Pausas)
                        linea += $"\t{pausa.FechaInicio.ToString("dd-MM-yyyy HH:mm:ss")} - {pausa.FechaFin.ToString("dd-MM-yyyy HH:mm:ss")}";

                    writer.WriteLine(linea);
                }

                return true;
            }
            catch(Exception ex)
            {
                Logger.Error("GuardarEnArchivo: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar la gestión.\n"+ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            
        }

        public static void GuardarEnArchivo(List<Gestion> gestiones, string rutaArchivo)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(rutaArchivo, false, Encoding.UTF8))
                {
                    writer.WriteLine($"Usuario\tID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario\tPausas");
                }
                int identificador = 1;
                foreach (var g in gestiones)
                {
                    using (StreamWriter writer = new StreamWriter(rutaArchivo, true, Encoding.UTF8))
                    {
                        string linea = $"{g.Usuario}\t{identificador}\t{g.Empresa.Nombre}\t{g.Empresa.NIF}\t{g.Tipo.Nombre}";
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
            catch (Exception ex)
            {
                Logger.Error("GuardarEnArchivo (2): " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Se ha producido un error al guardar la gestión.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static string ObtenerIdentificador(string rutaArchivo)
        {
            try
            {

                var lastLine = File.ReadLines(rutaArchivo, Encoding.UTF8).Last();

                string maxId = lastLine.Split('\t')[1];

                Int16 maxIdInt;

                if (maxId.Equals("ID"))
                {
                    maxIdInt = 1;
                }
                else
                {
                    if (!Int16.TryParse(maxId, out maxIdInt))
                    {
                        throw new Exception("No se puede obtener el identificador de la última gestión (no es un número).");
                    }
                    maxIdInt++;
                }

                return maxIdInt.ToString();
            }
            catch (Exception ex)
            {
                Logger.Error("ObtenerIdentificador: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return String.Empty;
            }

            
        }

         
        public static List<Gestion> ObtenerGestionesDeArchivoTabuladores(string rutaArchivo, bool invertidas)
        {
            try
            {
                List<Gestion> gestiones = new List<Gestion>();

                var lines = File.ReadAllLines(rutaArchivo, Encoding.UTF8);

                bool primera = true;
                foreach (var line in lines)
                {
                    if (primera)
                    {
                        primera = false;
                        continue;
                    }
                    if (line.Equals(""))
                        continue;


                    var atributos = line.Split('\t');

                    Gestion gestion = new Gestion();
                    gestion.Usuario = atributos[0];
                    gestion.Empresa = new Empresa();
                    gestion.Empresa.Nombre = atributos[2];
                    gestion.Empresa.NIF = atributos[3];
                    gestion.Tipo = new Tipo();
                    gestion.Tipo.Nombre = atributos[4];
                    if (atributos[5] == "SI")
                        gestion.Cobrar = true;
                    else
                        gestion.Cobrar = false;

                    DateTime fechaInicio, fechaFin;
                    if (!DateTime.TryParseExact(atributos[6], "dd-MM-yyyy HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out fechaInicio))
                    {
                        Logger.Warn("Error al cargar la fecha de inicio: " + line);
                        MessageBox.Show("Error al cargar la fecha de inicio: " + atributos[6] + "\n\n ID:" + atributos[1], "Error", MessageBoxButton.OK);
                        continue;
                    }
                    if (!DateTime.TryParseExact(atributos[7], "dd-MM-yyyy HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out fechaFin))
                    {
                        MessageBox.Show("Error al cargar la fecha de fin: " + atributos[7] + "\n\n ID:" + atributos[1], "Error", MessageBoxButton.OK);
                        continue;
                    }

                    gestion.FechaInicio = fechaInicio;
                    gestion.FechaFin = fechaFin;
                    gestion.TiempoTotal = atributos[8];
                    gestion.Comentario = atributos[9];

                    gestiones.Add(gestion);


                }


                if (invertidas)
                    gestiones.Reverse();

                return gestiones;
            }
            catch (Exception ex)
            {
                Logger.Error("ObtenerGestionesDeArchivoTabuladores: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al obtener la gestiones del archivo.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return new List<Gestion>();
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
                    if (!string.IsNullOrEmpty(linea))
                    {
                        lineasNoVacias.Add(linea);
                    }
                    else
                    {
                        lineaVaciaEncontrada = true;
                    }
                }

                if (lineaVaciaEncontrada)
                    File.WriteAllLines( rutaArchivo,lineasNoVacias.ToArray(),Encoding.UTF8);

                return lineasNoVacias;
            }
            catch (Exception ex)
            {
                Logger.Error("ComprobarLineasVacias: " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al comprobar si hay líneas vacías en el archivo de resultados.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }


        public static List<Gestion> ObtenerGestionesDeArchivoTabuladores(string rutaArchivo, bool invertidas, int cantidad)
        {

            try
            {
                List<Gestion> gestiones = new List<Gestion>();

                string[] lines;
                try
                {
                    lines = File.ReadAllLines(rutaArchivo,Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    return new List<Gestion>();
                }

                var lineasComprobadas = ComprobarLineasVacias(lines,rutaArchivo);

                if (lines.Length < 2)
                    return new List<Gestion>();

                if (lines.Length - 1 < cantidad)
                    cantidad = lines.Length - 1;



                List<string> lineasRecortadas = new List<string>();

                if (invertidas)
                {
                    lineasComprobadas.Reverse();
                    for(int i = 0; i < cantidad; i++)
                    {
                        lineasRecortadas.Add(lineasComprobadas[i]);
                    }
                }
                else
                {
                    for (int i = 1; i < cantidad; i++)
                    {
                        lineasRecortadas.Add(lineasComprobadas[i]);
                    }
                }



                foreach (var line in lineasRecortadas)
                {
                    var atributos = line.Split('\t');

                    Gestion gestion = new Gestion();
                    gestion.Usuario = atributos[0];
                    gestion.Empresa = new Empresa();
                    gestion.Empresa.Nombre = atributos[2];
                    gestion.Empresa.NIF = atributos[3];
                    gestion.Tipo = new Tipo();
                    gestion.Tipo.Nombre = atributos[4];
                    if (atributos[5] == "SI")
                        gestion.Cobrar = true;
                    else
                        gestion.Cobrar = false;

                    DateTime fechaInicio, fechaFin;
                    if (!DateTime.TryParseExact(atributos[6], "dd-MM-yyyy HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out fechaInicio))
                    {
                        Logger.Warn("Error al cargar la fecha de inicio: " + line);
                        MessageBox.Show("Error al cargar la fecha de inicio: " + atributos[6] + "\n\n ID:" + atributos[1], "Error", MessageBoxButton.OK);
                        continue;
                    }
                    if (!DateTime.TryParseExact(atributos[7], "dd-MM-yyyy HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out fechaFin))
                    {
                        MessageBox.Show("Error al cargar la fecha de fin: " + atributos[7] + "\n\n ID:" + atributos[1], "Error", MessageBoxButton.OK);
                        continue;
                    }

                    gestion.FechaInicio = fechaInicio;
                    gestion.FechaFin = fechaFin;
                    gestion.TiempoTotal = atributos[8];
                    gestion.Comentario = atributos[9];

                    gestiones.Add(gestion);
                }

                return gestiones;
            }
            catch (Exception ex)
            {
                Logger.Error("ObtenerGestionesDeArchivoTabuladores(string rutaArchivo, bool invertidas, int cantidad): " + ex.Message + "\n" + ex.StackTrace);
                MessageBox.Show("Error al obtener la gestiones del archivo.\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return new List<Gestion>();
            }

}


    }


    
}
