using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Escribe las gestiones en un .xlsx: un zip con unos pocos XML. Las fechas, el tiempo y el ID van como
    /// fechas y números de verdad, para poder ordenarlos y sumarlos en Excel.
    /// </summary>
    internal static class LibroExcel
    {
        private const string Principal = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string Relaciones = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string Paquete = "http://schemas.openxmlformats.org/package/2006";
        private const string Tipos = "application/vnd.openxmlformats-officedocument.spreadsheetml";

        /// <summary>Posición de cada estilo en cellXfs.</summary>
        private const int Normal = 0, Titulo = 1, Fecha = 2, Duracion = 3;

        private const int AnchoMaximo = 50;

        private static readonly Dictionary<string, string> PartesFijas = new()
        {
            ["[Content_Types].xml"] =
                $"<Types xmlns=\"{Paquete}/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                $"<Override PartName=\"/xl/workbook.xml\" ContentType=\"{Tipos}.sheet.main+xml\"/>" +
                $"<Override PartName=\"/xl/styles.xml\" ContentType=\"{Tipos}.styles+xml\"/>" +
                $"<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"{Tipos}.worksheet+xml\"/></Types>",
            ["_rels/.rels"] =
                $"<Relationships xmlns=\"{Paquete}/relationships\">" +
                $"<Relationship Id=\"rId1\" Type=\"{Relaciones}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>",
            ["xl/workbook.xml"] =
                $"<workbook xmlns=\"{Principal}\" xmlns:r=\"{Relaciones}\"><sheets><sheet name=\"Gestiones\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>",
            ["xl/_rels/workbook.xml.rels"] =
                $"<Relationships xmlns=\"{Paquete}/relationships\">" +
                $"<Relationship Id=\"rId1\" Type=\"{Relaciones}/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                $"<Relationship Id=\"rId2\" Type=\"{Relaciones}/styles\" Target=\"styles.xml\"/></Relationships>",
            ["xl/styles.xml"] =
                $"<styleSheet xmlns=\"{Principal}\">" +
                "<numFmts count=\"2\"><numFmt numFmtId=\"164\" formatCode=\"dd\\-mm\\-yyyy\\ hh:mm:ss\"/><numFmt numFmtId=\"165\" formatCode=\"[hh]:mm:ss\"/></numFmts>" +
                "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
                "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
                "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                "<cellXfs count=\"4\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
                "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
                "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/></cellXfs></styleSheet>"
        };

        public static byte[] Crear(IEnumerable<Gestion> gestiones)
        {
            using var memoria = new MemoryStream();
            using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var (nombre, contenido) in PartesFijas)
                {
                    using var escritor = new StreamWriter(zip.CreateEntry(nombre).Open(), new UTF8Encoding(false));
                    escritor.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + contenido);
                }

                using var hoja = XmlWriter.Create(zip.CreateEntry("xl/worksheets/sheet1.xml").Open(),
                    new XmlWriterSettings { Encoding = new UTF8Encoding(false), CloseOutput = true });
                EscribirHoja(hoja, gestiones.Select(g => g.Campos).Prepend(Gestion.Cabecera.Split('\t')).ToList());
            }

            return memoria.ToArray();
        }

        private static void EscribirHoja(XmlWriter xml, List<string[]> filas)
        {
            int columnas = filas.Max(f => f.Length);
            xml.WriteStartElement("worksheet", Principal);

            // Los títulos se quedan fijos al bajar.
            xml.WriteRaw("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");

            xml.WriteStartElement("cols");
            for (int c = 0; c < columnas; c++)
            {
                int letras = filas.Max(f => c < f.Length ? f[c].Length : 0);
                xml.WriteStartElement("col");
                Atributos(xml, ("min", c + 1), ("max", c + 1), ("width", Math.Min(letras + 3, AnchoMaximo)), ("customWidth", 1));
                xml.WriteEndElement();
            }
            xml.WriteEndElement();

            xml.WriteStartElement("sheetData");
            for (int f = 0; f < filas.Count; f++)
            {
                xml.WriteStartElement("row");
                Atributos(xml, ("r", f + 1));
                for (int c = 0; c < filas[f].Length; c++)
                    EscribirCelda(xml, $"{Letra(c)}{f + 1}", c, filas[f][c], titulo: f == 0);
                xml.WriteEndElement();
            }
            xml.WriteEndElement();

            xml.WriteStartElement("autoFilter");
            xml.WriteAttributeString("ref", $"A1:{Letra(columnas - 1)}{filas.Count}");
            xml.WriteEndElement();

            xml.WriteEndElement();
        }

        private static void EscribirCelda(XmlWriter xml, string posicion, int columna, string texto, bool titulo)
        {
            if (texto.Length == 0)
                return;

            var (numero, estilo) = titulo ? (null, Titulo) : Interpretar(columna, texto);
            xml.WriteStartElement("c");
            xml.WriteAttributeString("r", posicion);
            Atributos(xml, ("s", estilo));
            if (numero != null)
            {
                xml.WriteElementString("v", numero.Value.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                xml.WriteAttributeString("t", "inlineStr");
                xml.WriteStartElement("is");
                xml.WriteStartElement("t");
                xml.WriteAttributeString("xml", "space", null, "preserve");
                xml.WriteString(SinCaracteresProhibidos(texto));
                xml.WriteEndElement();
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }

        /// <summary>El número con el que Excel guarda el dato, según la columna. Null si es texto o no se entiende.</summary>
        private static (double? Numero, int Estilo) Interpretar(int columna, string texto) => columna switch
        {
            // Un ID con ceros delante los perdería.
            1 when int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                && id.ToString(CultureInfo.InvariantCulture) == texto => (id, Normal),
            6 or 7 when Gestion.TryParseFecha(texto, out DateTime fecha) && fecha.Year > 1900 => (fecha.ToOADate(), Fecha),
            8 when Gestion.ParsearTiempo(texto) is TimeSpan tiempo && tiempo >= TimeSpan.Zero => (tiempo.TotalDays, Duracion),
            _ => (null, Normal)
        };

        private static void Atributos(XmlWriter xml, params (string Nombre, int Valor)[] atributos)
        {
            foreach (var (nombre, valor) in atributos)
                xml.WriteAttributeString(nombre, valor.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>0 es A, 25 es Z y 26 es AA.</summary>
        private static string Letra(int columna) =>
            (columna < 26 ? "" : Letra(columna / 26 - 1)) + (char)('A' + columna % 26);

        /// <summary>Los caracteres de control no se admiten en XML: Excel daría el archivo por dañado.</summary>
        private static string SinCaracteresProhibidos(string texto) =>
            string.Concat(texto.EnumerateRunes().Where(r => r.Value > 0xFFFF || XmlConvert.IsXmlChar((char)r.Value)));
    }
}
