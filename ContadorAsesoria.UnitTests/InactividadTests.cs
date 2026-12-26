using ContadorAsesoria.Model;
using System;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    // El contador de Windows se sustituye para todo el proceso: estas pruebas no van en paralelo.
    [Collection("Gestión en curso")]
    public sealed class InactividadTests : IDisposable
    {
        private static readonly DateTime Nueve = new DateTime(2025, 2, 3, 9, 0, 0);

        private readonly Func<(uint, uint)> _contadorAnterior = Inactividad.Contador;
        private uint _ahora;
        private uint _uso;

        public InactividadTests() => Inactividad.Contador = () => (_ahora, _uso);

        public void Dispose() => Inactividad.Contador = _contadorAnterior;

        private static uint Ms(double minutos) => (uint)(minutos * 60_000);

        [Theory]
        [InlineData(1_000u)]
        [InlineData(uint.MaxValue - 600_000u)]  // el contador da la vuelta a los 49 días encendido
        public void Al_volver_devuelve_la_ausencia_hasta_que_se_reinicia(uint origen)
        {
            (_ahora, _uso) = (origen, origen);
            var inactividad = new Inactividad(TimeSpan.FromMinutes(15), TimeSpan.Zero, Nueve);

            // Se usa a las 9:05, se comprueba a las 9:06 y se vuelve a las 9:35.
            unchecked { (_ahora, _uso) = (origen + Ms(6), origen + Ms(5)); }
            Assert.Null(inactividad.Comprobar(TimeSpan.FromMinutes(6), Nueve.AddMinutes(6)));
            Assert.Equal(TimeSpan.FromMinutes(5), inactividad.Contado);

            unchecked { _ahora = origen + Ms(34); }
            Assert.True(inactividad.SinUsar);
            Assert.Null(inactividad.Comprobar(TimeSpan.FromMinutes(34), Nueve.AddMinutes(34)));

            unchecked { (_ahora, _uso) = (origen + Ms(36), origen + Ms(35)); }
            var esperada = new Ausencia(Nueve.AddMinutes(5), Nueve.AddMinutes(35), TimeSpan.FromMinutes(30),
                TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(35));
            Assert.Equal(esperada, inactividad.Comprobar(TimeSpan.FromMinutes(36), Nueve.AddMinutes(36)));
            Assert.Equal(esperada, inactividad.Comprobar(TimeSpan.FromMinutes(36), Nueve.AddMinutes(36)));
            Assert.True(inactividad.SinUsar);

            inactividad.Reiniciar(TimeSpan.FromMinutes(6), Nueve.AddMinutes(36));
            Assert.False(inactividad.SinUsar);
            Assert.Null(inactividad.Comprobar(TimeSpan.FromMinutes(6), Nueve.AddMinutes(36)));
        }

        [Fact]
        public void Un_rato_corto_o_un_uso_anterior_a_vigilar_no_es_una_ausencia()
        {
            (_ahora, _uso) = (Ms(60), Ms(1));
            var inactividad = new Inactividad(TimeSpan.FromMinutes(15), TimeSpan.Zero, Nueve);
            Assert.False(inactividad.SinUsar);
            Assert.Null(inactividad.Comprobar(TimeSpan.Zero, Nueve));

            (_ahora, _uso) = (Ms(74), Ms(74));
            Assert.Null(inactividad.Comprobar(TimeSpan.FromMinutes(14), Nueve.AddMinutes(14)));
            Assert.Equal(Nueve.AddMinutes(14), inactividad.UltimoUso);
        }

        [Theory]
        [InlineData(0, false)]  // desactivado
        [InlineData(20, true)]
        [InlineData(21, false)]
        public void Solo_avisa_a_partir_de_los_minutos_configurados(int minimo, bool avisa)
        {
            var inactividad = new Inactividad(TimeSpan.FromMinutes(minimo), TimeSpan.Zero, Nueve);
            _ahora = Ms(20);
            Assert.Equal(avisa, inactividad.SinUsar);
            _uso = _ahora;
            Assert.Equal(avisa, inactividad.Comprobar(TimeSpan.FromMinutes(20), Nueve.AddMinutes(20)) != null);
        }
    }
}
