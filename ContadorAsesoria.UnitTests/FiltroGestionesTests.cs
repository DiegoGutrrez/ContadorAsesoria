using ContadorAsesoria.Model;
using System;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public sealed class FiltroGestionesTests
    {
        private static readonly Gestion Ejemplo = new Gestion
        {
            Empresa = new Empresa { Nombre = "Panadería Lucena SL", NIF = "B12345678" },
            Tipo = new Tipo { Nombre = "Fiscal" },
            Cobrar = true,
            FechaInicio = new DateTime(2026, 12, 31, 23, 30, 0),
            FechaFin = new DateTime(2027, 1, 1, 0, 30, 0)
        };

        [Theory]
        [InlineData("", true)]
        [InlineData("panaderia", true)]
        [InlineData("LUCENA", true)]
        [InlineData("b1234", true)]
        [InlineData("talleres", false)]
        public void Empresa_busca_en_nombre_y_nif(string texto, bool esperado) =>
            Assert.Equal(esperado, new FiltroGestiones { Empresa = texto }.Cumple(Ejemplo));

        [Theory]
        [InlineData("2026-12-01", "2026-12-31", true)]   // el último día cuenta entero
        [InlineData("2026-12-31", null, true)]
        [InlineData("2027-01-01", null, false)]
        [InlineData(null, "2026-12-30", false)]
        public void Fechas_incluyen_los_dos_extremos(string? desde, string? hasta, bool esperado) =>
            Assert.Equal(esperado, new FiltroGestiones
            {
                Desde = desde == null ? null : DateTime.Parse(desde),
                Hasta = hasta == null ? null : DateTime.Parse(hasta)
            }.Cumple(Ejemplo));

        [Fact]
        public void Tipo_y_cobrable_se_combinan()
        {
            Assert.True(new FiltroGestiones { Tipo = "Fiscal", Cobrar = true }.Cumple(Ejemplo));
            Assert.False(new FiltroGestiones { Tipo = "Fiscal", Cobrar = false }.Cumple(Ejemplo));
            Assert.False(new FiltroGestiones { Tipo = "Laboral", Cobrar = true }.Cumple(Ejemplo));
        }

        [Fact]
        public void Vacio_solo_si_no_filtra_nada()
        {
            Assert.True(new FiltroGestiones().EstaVacio);
            Assert.False(new FiltroGestiones { Cobrar = false }.EstaVacio);
        }
    }
}
