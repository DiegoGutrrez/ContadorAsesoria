using System;
using System.Globalization;

namespace ContadorAsesoria.Model
{
    /// <summary>Cómo se muestran las horas, las fechas y los tiempos. En los archivos se escriben de otra forma.</summary>
    public static class Formato
    {
        private static readonly CultureInfo Español = CultureInfo.GetCultureInfo("es-ES");

        /// <summary>"9:05".</summary>
        public static string Hora(DateTime fecha) => fecha.ToString("H:mm", CultureInfo.InvariantCulture);

        /// <summary>"9:05:23", o "9:05" si no tiene segundos.</summary>
        public static string HoraExacta(DateTime fecha) =>
            fecha.ToString(fecha.Second == 0 ? "H:mm" : "H:mm:ss", CultureInfo.InvariantCulture);

        /// <summary>"22 dic".</summary>
        public static string Dia(DateTime fecha) => fecha.ToString("d MMM", Español).Replace(".", "");

        /// <summary>"22 dic, 9:05".</summary>
        public static string DiaYHora(DateTime fecha) => $"{Dia(fecha)}, {Hora(fecha)}";

        /// <summary>"Hoy, 9:05", "Ayer, 9:05" o "22 dic, 9:05".</summary>
        public static string DiaCercanoYHora(DateTime fecha, DateTime hoy) =>
            fecha.Date == hoy.Date ? $"Hoy, {Hora(fecha)}"
            : fecha.Date == hoy.Date.AddDays(-1) ? $"Ayer, {Hora(fecha)}"
            : DiaYHora(fecha);

        /// <summary>"Martes, 22 de diciembre", con el año si no es el actual.</summary>
        public static string DiaLargo(DateTime fecha, DateTime hoy)
        {
            string texto = fecha.ToString(fecha.Year == hoy.Year ? "dddd, d 'de' MMMM" : "dddd, d 'de' MMMM 'de' yyyy", Español);
            return char.ToUpper(texto[0], Español) + texto[1..];
        }

        /// <summary>"1:13:22". Las horas pueden pasar de 24.</summary>
        public static string Tiempo(TimeSpan tiempo) =>
            $"{(int)tiempo.TotalHours}:{tiempo.Minutes:00}:{tiempo.Seconds:00}";

        /// <summary>El tiempo total de una gestión como "1:13:22". Si no se entiende, tal y como está escrito.</summary>
        public static string Tiempo(string? tiempoTotal) =>
            Gestion.ParsearTiempo(tiempoTotal) is TimeSpan tiempo ? Tiempo(tiempo) : tiempoTotal ?? string.Empty;

        /// <summary>"1:13", sin segundos.</summary>
        public static string TiempoCorto(TimeSpan tiempo) => $"{(int)tiempo.TotalHours}:{tiempo.Minutes:00}";

        /// <summary>"40 segundos", "25 minutos" o "1 hora y 5 minutos".</summary>
        public static string DuracionEscrita(TimeSpan tiempo)
        {
            static string Contar(int n, string unidad) => $"{n} {unidad}{(n == 1 ? "" : "s")}";
            if (tiempo < TimeSpan.FromMinutes(1))
                return Contar((int)tiempo.TotalSeconds, "segundo");

            int horas = (int)tiempo.TotalHours;
            return horas == 0 ? Contar(tiempo.Minutes, "minuto")
                : tiempo.Minutes == 0 ? Contar(horas, "hora")
                : $"{Contar(horas, "hora")} y {Contar(tiempo.Minutes, "minuto")}";
        }

        /// <summary>"40 s", "22 min" o "1 h 22 min".</summary>
        public static string Duracion(TimeSpan tiempo)
        {
            if (tiempo < TimeSpan.FromMinutes(1))
                return $"{(int)tiempo.TotalSeconds} s";

            int horas = (int)tiempo.TotalHours;
            return horas == 0 ? $"{tiempo.Minutes} min"
                : tiempo.Minutes == 0 ? $"{horas} h"
                : $"{horas} h {tiempo.Minutes} min";
        }
    }
}
