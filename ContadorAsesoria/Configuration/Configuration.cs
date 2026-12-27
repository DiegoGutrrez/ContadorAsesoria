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

        /// <summary>En Inicio, el comentario, Cobrar e Iniciar van debajo de empresa y tipo en vez de al lado.</summary>
        public bool inicio_en_tres_filas { get; set; } = false;

        /// <summary>Tamaño de la interfaz, en tanto por ciento.</summary>
        public string fontsize { get; set; } = "100";
        public int gestiones_por_pagina { get; set; } = 100;


        public bool ventana_flotante { get; set; } = false;
        public int tamaño_gestion_en_curso { get; set; } = 0;
        public int posicion_gestion_en_curso { get; set; } = 0;

        /// <summary>Minutos sin usar el equipo para avisar al volver. Con 0 no se avisa.</summary>
        public int minutos_inactividad { get; set; } = 15;

        public int encoding { get; set; } = 1252;

        /// <summary>Cómo se dejó la ventana al cerrar el programa. Null la primera vez.</summary>
        public Ventana? ventana_principal { get; set; }

        /// <summary>Sitio y tamaño sin maximizar, en unidades de WPF.</summary>
        public sealed record Ventana(double izquierda, double arriba, double ancho, double alto, bool maximizada);

        public void Guardar() =>
            File.WriteAllText(Archivos.RutaConfiguracion, JsonConvert.SerializeObject(this, Formatting.Indented), Encoding.UTF8);
    }
}
