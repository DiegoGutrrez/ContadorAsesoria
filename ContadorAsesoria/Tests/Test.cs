using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ContadorAsesoria.Tests
{
    public static class Test
    {
        static Random random = new Random();

        public static void Generar(string filePath)
        {
            //string filePath = "ruta/del/archivo.txt";
            int numRecords = 10; // Puedes ajustar el número de registros que deseas generar.

            using (StreamWriter writer = new StreamWriter(filePath))
            {
                writer.WriteLine("ID\tNombre Empresa\tNIF\tTipo\tCobrar\tFecha Inicio\tFecha final\tTiempoTotal\tComentario");

                for (int id = 1; id <= numRecords; id++)
                {
                    string nombreEmpresa = GenerateRandomString(10);
                    string nif = GenerateRandomNIF();
                    string tipo = GenerateRandomTipo();
                    string cobrar;
                    if (random.Next(1, 4) == 1)
                        cobrar = "SI";
                    else
                        cobrar = "NO";
                    DateTime fechaInicio = GenerateRandomDateTime();
                    DateTime fechaFinal = fechaInicio.AddHours(random.Next(1, 24));
                    double tiempoTotal = (fechaFinal - fechaInicio).TotalHours;
                    string comentario = GenerateRandomString(20);

                    string line = $"{id}\t{nombreEmpresa}\t{nif}\t{tipo}\t{cobrar:F2}\t{fechaInicio.ToString("dd-MM-yyyy HH:mm:ss")}\t{fechaFinal.ToString("dd-MM-yyyy HH:mm:ss")}\t{tiempoTotal:F2}\t{comentario}";

                    writer.WriteLine(line);
                }

                Console.WriteLine("Archivo generado con éxito.");
            }
        }

        public static string GenerateRandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        public static string GenerateRandomNIF()
        {
            return $"{random.Next(10000000, 99999999)}-{random.Next(1, 9)}";
        }

        public static string GenerateRandomTipo()
        {
            string[] tipos = { "110", "Fiscal", "Contable", "Asesoramiento", "303" };
            return tipos[random.Next(tipos.Length)];
        }

        public static DateTime GenerateRandomDateTime()
        {
            DateTime start = new DateTime(2020, 1, 1);
            int range = (DateTime.Today - start).Days;
            return start.AddDays(random.Next(range)).AddHours(random.Next(0, 24)).AddMinutes(random.Next(0, 60)).AddSeconds(random.Next(0, 60));
        }
    }
}
