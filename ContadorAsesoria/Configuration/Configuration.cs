using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ContadorAsesoria.Configuration
{
    public class Configuration
    {
        public string usuario {  get; set; } = string.Empty;
        public string ruta_archivo_resultados  { get; set; } = "datos/resultados.txt";
        public string ruta_archivo_empresas { get; set; } = "datos/empresas.txt";

        public string ruta_archivo_tipos { get; set; } = "datos/tipos.txt";

        public int gestiones_recientes = 5;
        public string fontsize { get; set; } = "100";

        public int encoding { get; set; } = 1252;
    }
}
