using Newtonsoft.Json;
using ContadorAsesoria.Model;
using System.IO;
using System.Text;

namespace ContadorAsesoria.Configuration
{
    public class Configuration
    {
        public string usuario {  get; set; } = string.Empty;
        public string ruta_archivo_resultados  { get; set; } = "datos/resultados.txt";
        public string ruta_archivo_empresas { get; set; } = "datos/empresas.txt";

        public string ruta_archivo_tipos { get; set; } = "datos/tipos.txt";

        public int gestiones_recientes = 5;
        /// <summary>Tamaño de la interfaz, en tanto por ciento.</summary>
        public string fontsize { get; set; } = "100";
        public int gestiones_por_pagina { get; set; } = 100;


        public bool ventana_flotante { get; set; } = false;
        public int tamaño_gestion_en_curso { get; set; } = 0;
        public int posicion_gestion_en_curso { get; set; } = 0;

        /// <summary>Minutos sin usar el equipo para avisar al volver. Con 0 no se avisa.</summary>
        public int minutos_inactividad { get; set; } = 15;

        public int encoding { get; set; } = 1252;

        public void Guardar() =>
            File.WriteAllText(Archivos.RutaConfiguracion, JsonConvert.SerializeObject(this, Formatting.Indented), Encoding.UTF8);
    }
}
