using ContadorAsesoria.Model;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public class ExportacionTests
    {
        private const string Linea = "marta\t7\tBar; Olivos\tB1\tConsulta\tSI\t22-12-2026 09:00:00\t22-12-2026 10:00:00\t00:50:00\t-di \"sí\"" +
            "\t22-12-2026 09:10:00 - 22-12-2026 09:15:00\t22-12-2026 09:20:00 - 22-12-2026 09:25:00";

        [Fact]
        public void Csv_TieneTodosLosDatosYEscapaLosEspeciales()
        {
            Assert.True(Gestion.TryParse(Linea, out Gestion gestion));
            string ruta = Path.GetTempFileName();
            try
            {
                Exportacion.GuardarCsv(ruta, new[] { gestion });

                Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(ruta)[..3]);
                Assert.Equal(Gestion.Cabecera.Replace('\t', ';') + "\r\n" +
                    "marta;7;\"Bar; Olivos\";B1;Consulta;SI;22-12-2026 09:00:00;22-12-2026 10:00:00;00:50:00;\" -di \"\"sí\"\"\"" +
                    ";22-12-2026 09:10:00 - 22-12-2026 09:15:00;22-12-2026 09:20:00 - 22-12-2026 09:25:00\r\n", File.ReadAllText(ruta));
            }
            finally
            {
                File.Delete(ruta);
            }
        }

        [Fact]
        public void Excel_TieneFechasYTiemposDeVerdadYLoDemasComoTexto()
        {
            Assert.True(Gestion.TryParse(Linea.Replace("-di", "=di\u0001 😀"), out Gestion gestion));
            string ruta = Path.Combine(Environment.GetEnvironmentVariable("CAPTURAS") ?? Path.GetTempPath(), "exportacion.xlsx");
            Exportacion.GuardarExcel(ruta, new[] { gestion });

            using (var zip = ZipFile.OpenRead(ruta))
            using (var hoja = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open())
            {
                var fila = XDocument.Load(hoja).Descendants().Where(e => e.Name.LocalName == "row").Last();
                var valores = fila.Elements().ToDictionary(c => (string)c.Attribute("r")!, c => c.Value);
                Assert.Equal(12, valores.Count);
                Assert.Equal("7", valores["B2"]);
                Assert.Equal(new DateTime(2026, 12, 22, 9, 0, 0).ToOADate(), double.Parse(valores["G2"], System.Globalization.CultureInfo.InvariantCulture));
                Assert.Equal(50.0 / 1440, double.Parse(valores["I2"], System.Globalization.CultureInfo.InvariantCulture), 10);
                Assert.Equal("=di 😀 \"sí\"", valores["J2"]);
                Assert.Equal("22-12-2026 09:20:00 - 22-12-2026 09:25:00", valores["L2"]);
            }

            if (Environment.GetEnvironmentVariable("CAPTURAS") == null)
                File.Delete(ruta);
        }
    }
}
