using ContadorAsesoria.Model;
using System;
using System.Linq;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Reparto por días de Seguimiento. El 22 de diciembre de 2026 es martes.</summary>
    public class DiasConGestionesTests
    {
        private static readonly DateTime Martes = new(2026, 12, 22);

        private static Gestion G(int dia, double desde, double hasta) => new()
        {
            FechaInicio = new DateTime(2026, 12, dia).AddHours(desde),
            FechaFin = new DateTime(2026, 12, dia).AddHours(hasta)
        };

        private static int[] Numeros(DiasConGestiones dias, DateTime dia) => dias.Semana(dia).Select(d => d.Day).ToArray();

        [Fact]
        public void De_lunes_a_viernes_y_el_fin_de_semana_si_tiene_gestiones()
        {
            var dias = new DiasConGestiones(new[] { G(19, 10, 11) }, Martes);
            Assert.Equal(new[] { 21, 22, 23, 24, 25 }, Numeros(dias, Martes));
            Assert.Equal(new[] { 14, 15, 16, 17, 18, 19 }, Numeros(dias, new DateTime(2026, 12, 20)));
            Assert.Equal(new DateTime(2026, 12, 19), dias.SemanaAnterior(Martes));
        }

        [Fact]
        public void No_se_pasa_de_hoy_salvo_que_haya_gestiones()
        {
            var dias = new DiasConGestiones(Array.Empty<Gestion>(), Martes);
            Assert.True(dias.SePuedeAbrir(Martes));
            Assert.False(dias.SePuedeAbrir(Martes.AddDays(1)));
            Assert.Null(dias.SemanaSiguiente(Martes));
            Assert.Equal(new DateTime(2026, 12, 21), dias.SemanaSiguiente(new DateTime(2026, 12, 16)));

            dias = new DiasConGestiones(new[] { G(30, 10, 11) }, Martes);
            Assert.Equal(new DateTime(2026, 12, 30), dias.SemanaSiguiente(Martes));
        }

        [Fact]
        public void En_fin_de_semana_sin_gestiones_se_abre_el_viernes()
        {
            var sabado = new DateTime(2026, 12, 26);
            Assert.Equal(new DateTime(2026, 12, 25), new DiasConGestiones(Array.Empty<Gestion>(), sabado).Hoy);
            Assert.Equal(sabado, new DiasConGestiones(new[] { G(26, 10, 11) }, sabado).Hoy);
        }

        [Fact]
        public void La_que_pasa_de_medianoche_esta_en_los_dos_dias()
        {
            var noche = G(22, 23, 25.5);
            var dias = new DiasConGestiones(new[] { noche, G(22, 9, 10), G(21, 23, 24) }, Martes);
            Assert.Equal(2, dias.Del(Martes).Count);
            Assert.Same(noche, dias.Del(Martes)[1]);
            Assert.Same(noche, Assert.Single(dias.Del(Martes.AddDays(1))));

            Assert.Equal(new EscalaTiempos(Martes.AddHours(8), Martes.AddDays(1)), DiasConGestiones.Escala(Martes, dias.Del(Martes)));
            Assert.Equal(new EscalaTiempos(Martes.AddDays(1), Martes.AddDays(1).AddHours(19)),
                DiasConGestiones.Escala(Martes.AddDays(1), new[] { noche }));
        }

        [Fact]
        public void La_regla_va_de_8_a_19_y_se_amplia_por_horas()
        {
            Assert.Equal(new EscalaTiempos(Martes.AddHours(8), Martes.AddHours(19)), DiasConGestiones.Escala(Martes, new[] { G(22, 9, 10) }));
            Assert.Equal(new EscalaTiempos(Martes.AddHours(6), Martes.AddHours(21)), DiasConGestiones.Escala(Martes, new[] { G(22, 6.5, 20.1) }));

            // Una antigua con el fin antes que el inicio no puede romper la regla.
            Assert.Equal(new EscalaTiempos(Martes.AddHours(8), Martes.AddHours(19)), DiasConGestiones.Escala(Martes, new[] { G(22, 12, 9) }));
        }
    }
}
