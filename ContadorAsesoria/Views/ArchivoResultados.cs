using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using System;

namespace ContadorAsesoria.Views
{
    public static class ArchivoResultados
    {
        /// <summary>Hace un cambio en el archivo de resultados. Si falla, avisa y deja volver a intentarlo.</summary>
        public static bool Intentar(string accion, Action<string> operacion) =>
            Mensaje.Intentar($"No se ha podido {accion} la gestión", () => operacion(Global.GlobalConfiguration.ruta_archivo_resultados));
    }
}
