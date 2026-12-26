using System;
using System.Collections.Generic;
using System.Linq;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Reparte las gestiones por días para la pantalla Seguimiento. Una que pasa de medianoche está en
    /// todos los días que toca. Se trabaja de lunes a viernes: el fin de semana solo cuenta si tiene gestiones.
    /// </summary>
    public sealed class DiasConGestiones
    {
        private readonly List<Gestion> _gestiones;
        private readonly DateTime _hoy;

        public DiasConGestiones(IEnumerable<Gestion> gestiones, DateTime hoy)
        {
            _gestiones = gestiones.ToList();
            _hoy = hoy.Date;
        }

        /// <summary>Las de un día, por orden de inicio.</summary>
        public List<Gestion> Del(DateTime dia) =>
            _gestiones.Where(g => Toca(g, dia)).OrderBy(g => g.FechaInicio).ThenBy(g => g.FechaFin).ToList();

        private static bool Toca(Gestion g, DateTime dia) =>
            g.FechaInicio.Date == dia.Date || (g.FechaInicio < dia.Date && g.FechaFin > dia.Date);

        /// <summary>Días que se muestran de una semana.</summary>
        public List<DateTime> Semana(DateTime dia) =>
            Enumerable.Range(0, 7).Select(i => Lunes(dia).AddDays(i)).Where(d => !FinDeSemana(d) || HayEn(d)).ToList();

        /// <summary>Hoy. En un fin de semana sin gestiones, el viernes.</summary>
        public DateTime Hoy => FinDeSemana(_hoy) && !HayEn(_hoy) ? Lunes(_hoy).AddDays(4) : _hoy;

        /// <summary>Los días que aún no han llegado no se abren, salvo que ya tengan gestiones.</summary>
        public bool SePuedeAbrir(DateTime dia) => dia <= _hoy || HayEn(dia);

        /// <summary>El último día de la semana anterior.</summary>
        public DateTime SemanaAnterior(DateTime dia) => Semana(Lunes(dia).AddDays(-7)).Last();

        /// <summary>El primer día de la semana siguiente, o null si todavía no hay nada que ver en ella.</summary>
        public DateTime? SemanaSiguiente(DateTime dia)
        {
            var abiertos = Semana(Lunes(dia).AddDays(7)).Where(SePuedeAbrir).ToList();
            return abiertos.Count > 0 ? abiertos[0] : null;
        }

        /// <summary>De 8 a 19, o más si hay gestiones antes o después.</summary>
        public static EscalaTiempos Escala(DateTime dia, IReadOnlyCollection<Gestion> gestiones)
        {
            var hora = TimeSpan.FromHours(1);
            DateTime medianoche = dia.Date.AddDays(1), desde = dia.Date.AddHours(8), hasta = dia.Date.AddHours(19);
            foreach (var g in gestiones)
            {
                DateTime inicio = g.FechaInicio < dia.Date ? dia.Date : g.FechaInicio;
                DateTime fin = g.FechaFin > medianoche ? medianoche : g.FechaFin;
                if (inicio < desde) desde = EscalaTiempos.Suelo(inicio, hora);
                if (inicio > hasta) hasta = EscalaTiempos.Techo(inicio, hora);
                if (fin > hasta) hasta = EscalaTiempos.Techo(fin, hora);
            }
            return new EscalaTiempos(desde, hasta);
        }

        private bool HayEn(DateTime dia) => _gestiones.Any(g => Toca(g, dia));

        private static bool FinDeSemana(DateTime dia) => dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

        private static DateTime Lunes(DateTime dia) => dia.Date.AddDays(-(((int)dia.DayOfWeek + 6) % 7));
    }
}
