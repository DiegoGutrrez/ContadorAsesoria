using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using System;
using System.Windows;

namespace ContadorAsesoria.Views
{
    /// <summary>Cambios en el archivo de resultados. Si fallan, se avisa y se puede volver a intentar.</summary>
    public static class ArchivoResultados
    {
        public static bool Agregar(Gestion gestion) => Intentar("guardar", gestion.Agregar);

        /// <summary>Guarda los cambios de una gestión. Si ya se había exportado, pregunta antes.</summary>
        public static bool GuardarCambios(Gestion gestion) =>
            (!gestion.HaCambiado || Confirmar(gestion, "guardar",
                "Si guarda los cambios, corríjalos también en el archivo exportado. No volverá a salir entre las no exportadas.",
                "Guardar de todos modos"))
            && Intentar("guardar", gestion.GuardarCambios);

        /// <summary>Elimina una gestión. Si ya se había exportado, pregunta antes.</summary>
        public static bool Eliminar(Gestion gestion) =>
            Confirmar(gestion, "eliminar", "Si la elimina, seguirá estando en el archivo exportado.", "Eliminar de todos modos")
            && Intentar("eliminar", gestion.Eliminar);

        private static bool Confirmar(Gestion gestion, string accion, string consecuencia, string si)
        {
            DateTime? exportada = null;
            if (!Intentar(accion, ruta => exportada = Exportadas.Fecha(ruta, gestion)))
                return false;

            return exportada is not DateTime fecha
                || Mensaje.Mostrar("Esta gestión ya se ha exportado", $"Se exportó el {fecha:dd/MM/yyyy} a las {fecha:HH:mm}. {consecuencia}",
                    error: false, si: si, no: "Cancelar") == MessageBoxResult.Yes;
        }

        private static bool Intentar(string accion, Action<string> operacion) =>
            Mensaje.Intentar($"No se ha podido {accion} la gestión", () => operacion(Global.GlobalConfiguration.ruta_archivo_resultados));
    }
}
