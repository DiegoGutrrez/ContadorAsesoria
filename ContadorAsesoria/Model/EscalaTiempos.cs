using System;
using System.Collections.Generic;

namespace ContadorAsesoria.Model
{
    /// <summary>Trozo de tiempo que abarca una regla horaria. Convierte horas en posiciones de 0 a 1 y al revés.</summary>
    public sealed record EscalaTiempos(DateTime Desde, DateTime Hasta)
    {
        private static readonly TimeSpan Margen = TimeSpan.FromMinutes(20);
        private static readonly TimeSpan MediaHora = TimeSpan.FromMinutes(30);
        private static readonly int[] Pasos = { 15, 30, 60, 120, 180, 360, 720, 1440 };

        /// <summary>
        /// La que encuadra una gestión: con un margen a cada lado y de media en media hora, sin salirse
        /// de los días en los que empieza y termina.
        /// </summary>
        public static EscalaTiempos Para(DateTime inicio, DateTime fin)
        {
            DateTime desde = inicio - inicio.Date > Margen ? Suelo(inicio - Margen, MediaHora) : inicio.Date;
            DateTime hasta = Techo(fin + Margen, MediaHora);
            DateTime medianoche = fin.Date.AddDays(1);
            return new EscalaTiempos(desde, hasta < medianoche ? hasta : medianoche);
        }

        public TimeSpan Duracion => Hasta - Desde;

        public double Posicion(DateTime hora) => (hora - Desde).TotalSeconds / Duracion.TotalSeconds;

        public DateTime Hora(double posicion) => Desde + Duracion * Math.Clamp(posicion, 0, 1);

        public bool Contiene(DateTime hora) => hora >= Desde && hora <= Hasta;

        /// <summary>Horas que se escriben en la regla, sin que se junten aunque sea estrecha.</summary>
        public List<DateTime> Marcas(double ancho, double separacionMinima = 46)
        {
            double minutos = Duracion.TotalMinutes;
            int minimo = minutos <= 180 ? 15 : minutos <= 420 ? 30 : 60;
            bool Cabe(int paso) => minutos / paso * separacionMinima <= ancho;

            int elegido = Array.Find(Pasos, p => p >= minimo && Cabe(p));
            if (elegido == 0)
            {
                elegido = Pasos[^1];
                while (!Cabe(elegido) && elegido < int.MaxValue / 2)
                    elegido *= 2;
            }

            var paso = TimeSpan.FromMinutes(elegido);
            var marcas = new List<DateTime>();
            DateTime marca = Desde.Date + Math.Ceiling((Desde - Desde.Date) / paso) * paso;
            for (; marca <= Hasta; marca += paso)
                marcas.Add(marca);
            return marcas;
        }

        public static DateTime Suelo(DateTime hora, TimeSpan paso) => new DateTime(hora.Ticks - hora.Ticks % paso.Ticks, hora.Kind);

        public static DateTime Techo(DateTime hora, TimeSpan paso)
        {
            DateTime suelo = Suelo(hora, paso);
            return suelo == hora ? hora : suelo + paso;
        }
    }
}
