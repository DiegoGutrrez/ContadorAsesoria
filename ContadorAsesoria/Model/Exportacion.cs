using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ContadorAsesoria.Model
{
    /// <summary>Pasa las gestiones a otros programas con las mismas columnas que el archivo de resultados.</summary>
    public static class Exportacion
    {
        /// <summary>El que espera Excel en español.</summary>
        private const char SeparadorCsv = ';';

        /// <summary>Guarda un libro de Excel (.xlsx).</summary>
        public static void GuardarExcel(string ruta, IEnumerable<Gestion> gestiones) =>
            File.WriteAllBytes(ruta, LibroExcel.Crear(gestiones));

        /// <summary>Guarda un CSV que Excel abre directamente. La marca del principio (BOM) es para los acentos.</summary>
        public static void GuardarCsv(string ruta, IEnumerable<Gestion> gestiones) =>
            File.WriteAllText(ruta, Texto(gestiones, SeparadorCsv), new UTF8Encoding(true));

        /// <summary>Separado por tabuladores: al pegarlo en Excel, cada dato va a su celda.</summary>
        public static string TextoParaCopiar(IEnumerable<Gestion> gestiones) => Texto(gestiones, '\t');

        private static string Texto(IEnumerable<Gestion> gestiones, char separador)
        {
            var texto = new StringBuilder();
            foreach (var campos in gestiones.Select(g => g.Campos).Prepend(Gestion.Cabecera.Split('\t')))
                texto.AppendJoin(separador, campos.Select(c => Escapar(c, separador))).Append("\r\n");

            return texto.ToString();
        }

        private static string Escapar(string campo, char separador)
        {
            // Excel tomaría por una fórmula un comentario como "-revisar". Con un espacio delante es texto.
            if (campo.Length > 0 && "=+-@".Contains(campo[0]))
                campo = " " + campo;

            return campo.Contains(separador) || campo.Contains('"') ? $"\"{campo.Replace("\"", "\"\"")}\"" : campo;
        }
    }
}
