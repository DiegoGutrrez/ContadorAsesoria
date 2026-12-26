using ContadorAsesoria.Model;
using System;
using System.Linq;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Regla de tiempos: lo que se arrastra, se escribe o se deja como está.</summary>
    public sealed class TiemposEditablesTests
    {
        private static readonly DateTime Dia = new(2026, 12, 22);

        private static DateTime H(string hora, int dias = 0) => Dia.AddDays(dias) + TimeSpan.Parse(hora);

        /// <summary>Tal y como se lee del archivo. Las horas son inicio, pausas y fin.</summary>
        private static Gestion Crear(string total, params DateTime[] puntos)
        {
            string F(DateTime f) => f.ToString("dd-MM-yyyy HH:mm:ss");
            string linea = $"ana\t1\tUno SL\tB1\tFiscal\tSI\t{F(puntos[0])}\t{F(puntos[^1])}\t{total}\tnota";
            for (int i = 1; i < puntos.Length - 1; i += 2)
                linea += $"\t{F(puntos[i])} - {F(puntos[i + 1])}";
            Assert.True(Gestion.TryParse(linea, out var gestion));
            return gestion;
        }

        private static Gestion ConPausa() => Crear("01:13:20", H("9:30:15"), H("10:10:42"), H("10:32:07"), H("11:05:09"));

        private static string Texto(TiemposEditables t) => string.Join(" ", new[] { t.Inicio }
            .Concat(t.Pausas.SelectMany(p => new[] { p.Inicio, p.Fin })).Append(t.Fin)
            .Select(p => p.Valor is DateTime v ? (v.Date == Dia ? "" : (v.Date - Dia).Days + "d") + v.ToString("H:mm:ss") : "?"));

        [Fact]
        public void Abrir_y_guardar_sin_cambios_no_altera_la_linea()
        {
            var gestion = ConPausa();   // el total medido no coincide con la resta: hay que respetarlo
            var tiempos = new TiemposEditables(gestion);
            var copia = gestion.CopiarParaEditar();

            Assert.False(tiempos.HayCambios);
            Assert.Equal("01:13:20", tiempos.TiempoTotal);
            Assert.Null(tiempos.AplicarA(copia));
            Assert.Equal(gestion.ALinea(), copia.ALinea());
        }

        [Fact]
        public void Arrastrar_un_punto_no_toca_los_segundos_de_los_demas()
        {
            var gestion = ConPausa();
            var tiempos = new TiemposEditables(gestion);
            var fin = tiempos.Pausas[0].Fin;

            tiempos.Arrastrar(fin, H("10:39:48"), H("10:32:07"));

            Assert.Equal("9:30:15 10:10:42 10:40:00 11:05:09", Texto(tiempos));
            Assert.Equal("01:05:36", tiempos.TiempoTotal);
            Assert.True(tiempos.HayCambios);

            // De vuelta al minuto de partida, todo queda como estaba.
            tiempos.Arrastrar(fin, H("10:32:20"), H("10:32:07"));
            Assert.False(tiempos.HayCambios);
            Assert.Equal("01:13:20", tiempos.TiempoTotal);
        }

        [Fact]
        public void Los_puntos_no_se_cruzan_ni_salen_del_dia()
        {
            var tiempos = new TiemposEditables(ConPausa());
            var pausa = tiempos.Pausas[0];

            tiempos.Arrastrar(pausa.Inicio, H("8:00"), pausa.Inicio.Valor!.Value);
            Assert.Equal("9:30:15 9:31:00 10:32:07 11:05:09", Texto(tiempos));
            tiempos.Arrastrar(pausa.Inicio, H("23:00"), pausa.Inicio.Valor!.Value);
            Assert.Equal("9:30:15 10:31:00 10:32:07 11:05:09", Texto(tiempos));
            tiempos.Arrastrar(tiempos.Inicio, H("20:00", -1), H("9:30:15"));
            tiempos.Arrastrar(tiempos.Fin, H("3:00", 1), H("11:05:09"));
            Assert.Equal("0:00:00 10:31:00 10:32:07 23:59:00", Texto(tiempos));
            Assert.Null(tiempos.Error);
        }

        [Fact]
        public void Las_flechas_mueven_un_minuto_y_conservan_los_segundos()
        {
            var tiempos = new TiemposEditables(ConPausa());
            tiempos.MoverMinutos(tiempos.Inicio, 1);
            tiempos.MoverMinutos(tiempos.Fin, -1);
            Assert.Equal("9:31:15 10:10:42 10:32:07 11:04:09", Texto(tiempos));

            for (int i = 0; i < 100; i++)
                tiempos.MoverMinutos(tiempos.Inicio, 1);
            Assert.Equal("10:09:00 10:10:42 10:32:07 11:04:09", Texto(tiempos));
        }

        [Fact]
        public void Una_pausa_de_segundos_no_cambia_sola()
        {
            var tiempos = new TiemposEditables(Crear("00:59:40", H("9:00"), H("9:30:10"), H("9:30:30"), H("10:00")));
            var pausa = tiempos.Pausas[0];
            tiempos.MoverMinutos(pausa.Inicio, 1);
            tiempos.MoverMinutos(pausa.Fin, -1);
            Assert.False(tiempos.HayCambios);
            tiempos.MoverMinutos(pausa.Fin, 1);
            Assert.Equal("9:00:00 9:30:10 9:31:30 10:00:00", Texto(tiempos));
        }

        [Theory]
        [InlineData("10:40", "10:40:00")]
        [InlineData(" 10:40:33 ", "10:40:33")]
        [InlineData("10:4", "?")]
        [InlineData("25:00", "?")]
        [InlineData("", "?")]
        public void Se_escribe_con_segundos_o_sin_ellos(string texto, string esperado)
        {
            var tiempos = new TiemposEditables(ConPausa());
            Assert.Equal(esperado != "?", tiempos.Escribir(tiempos.Pausas[0].Fin, texto));
            Assert.Equal($"9:30:15 10:10:42 {esperado} 11:05:09", Texto(tiempos));
            Assert.Equal(esperado == "?", tiempos.Error != null);
            Assert.Equal(esperado == "?", tiempos.EnOrden() == null);
        }

        [Fact]
        public void Lo_escrito_fuera_de_la_gestion_se_explica_y_no_se_aplica()
        {
            var gestion = ConPausa();
            var tiempos = new TiemposEditables(gestion);
            tiempos.Escribir(tiempos.Pausas[0].Fin, "12:00");
            Assert.StartsWith("La pausa de 10:10:42 a 12:00:00 queda fuera", tiempos.Error);
            Assert.Null(tiempos.TiempoTotal);
            Assert.NotNull(tiempos.AplicarA(gestion));
            Assert.Equal(ConPausa().ALinea(), gestion.ALinea());
        }

        [Fact]
        public void Las_pausas_añadidas_caben_y_se_pueden_quitar()
        {
            var tiempos = new TiemposEditables(Crear("01:35:00", H("9:30"), H("11:05")));
            for (int i = 0; i < 12; i++)
            {
                tiempos.AñadirPausa();
                Assert.Null(tiempos.Error);
                Assert.NotNull(tiempos.EnOrden());
                Assert.Equal(tiempos.Pausas.OrderBy(p => p.Inicio.Valor), tiempos.Pausas);
            }

            Assert.Equal(12, tiempos.Pausas.Count);
            foreach (var pausa in tiempos.Pausas.ToList())
                tiempos.QuitarPausa(pausa);
            Assert.False(tiempos.HayCambios);
        }

        [Fact]
        public void Sin_sitio_la_pausa_queda_vacia_para_escribirla()
        {
            var tiempos = new TiemposEditables(Crear("00:02:00", H("9:30"), H("9:32")));
            var pausa = tiempos.AñadirPausa();
            Assert.Null(pausa.Inicio.Valor);
            Assert.StartsWith("La pausa 1 no está completa", tiempos.Error);
            tiempos.Escribir(pausa.Inicio, "9:30:30");
            tiempos.Escribir(pausa.Fin, "9:31");
            Assert.Equal("00:01:30", tiempos.TiempoTotal);
        }

        [Fact]
        public void Una_gestion_que_pasa_de_medianoche()
        {
            var tiempos = new TiemposEditables(Crear("01:00:00", H("23:10"), H("23:50"), H("0:20", 1), H("0:40", 1)));
            Assert.True(tiempos.PideDiaFin);
            var pausa = tiempos.Pausas[0];

            // El día de cada extremo de la pausa sale de la hora escrita.
            tiempos.Escribir(pausa.Fin, "23:55");
            Assert.Equal("23:10:00 23:50:00 23:55:00 1d0:40:00", Texto(tiempos));
            tiempos.Escribir(pausa.Fin, "0:05");
            tiempos.Escribir(pausa.Inicio, "0:01");
            Assert.Equal("23:10:00 1d0:01:00 1d0:05:00 1d0:40:00", Texto(tiempos));
            Assert.Equal("01:26:00", tiempos.TiempoTotal);

            tiempos.Arrastrar(pausa.Inicio, H("23:58"), pausa.Inicio.Valor!.Value);
            Assert.Equal("23:10:00 23:58:00 1d0:05:00 1d0:40:00", Texto(tiempos));

            tiempos.CambiarDia(Dia.AddDays(-3));
            Assert.Equal("-3d23:10:00 -3d23:58:00 -2d0:05:00 -2d0:40:00", Texto(tiempos));
            Assert.Null(tiempos.Error);
        }

        [Fact]
        public void Una_gestion_nueva_se_escribe_entera()
        {
            var tiempos = new TiemposEditables(new Gestion(), Dia);
            Assert.Null(tiempos.EnOrden());
            Assert.StartsWith("Falta la hora de inicio", tiempos.Error);
            var pausa = tiempos.AñadirPausa();
            tiempos.Escribir(tiempos.Inicio, "23:00");
            tiempos.Escribir(pausa.Inicio, "0:10");
            tiempos.Escribir(pausa.Fin, "0:20");
            tiempos.Escribir(tiempos.Fin, "1:00");
            Assert.True(tiempos.PideDiaFin);
            Assert.StartsWith("La fecha de fin no puede ser anterior", tiempos.Error);

            tiempos.CambiarDiaFin(Dia.AddDays(1));
            Assert.Null(tiempos.Error);
            Assert.Equal("23:00:00 1d0:10:00 1d0:20:00 1d1:00:00", Texto(tiempos));
            Assert.Equal("01:50:00", tiempos.TiempoTotal);

            tiempos.CambiarDia(null);
            Assert.StartsWith("Falta la fecha", tiempos.Error);
        }

        [Fact]
        public void Una_antigua_incoherente_se_puede_guardar_si_no_se_toca()
        {
            var gestion = Crear("00:30:00", H("10:00"), H("9:00"), H("9:10"), H("11:00"));
            var tiempos = new TiemposEditables(gestion);
            Assert.Null(tiempos.Error);
            Assert.False(tiempos.HayCambios);
            Assert.Null(tiempos.EnOrden());
            Assert.Equal("00:30:00", tiempos.TiempoTotal);

            tiempos.MoverMinutos(tiempos.Inicio, 1);    // sin regla no se arrastra nada
            Assert.False(tiempos.HayCambios);
            tiempos.Escribir(tiempos.Fin, "11:30");
            Assert.Contains("queda fuera", tiempos.Error);
            tiempos.QuitarPausa(tiempos.Pausas[0]);
            Assert.Equal("01:30:00", tiempos.TiempoTotal);
        }

        // ------------------------------------------------------------
        //  Escala
        // ------------------------------------------------------------

        [Theory]
        [InlineData("9:30", "11:05", 0, "9:00", "11:30", 0)]     // la del diseño
        [InlineData("0:10", "23:50", 0, "0:00", "0:00", 1)]
        [InlineData("23:10", "0:40", 1, "22:30", "1:00", 1)]
        [InlineData("0:00", "0:00", 0, "0:00", "0:30", 0)]
        public void Encuadra_la_gestion(string inicio, string fin, int diasFin, string desde, string hasta, int diasHasta)
        {
            var escala = EscalaTiempos.Para(H(inicio), H(fin, diasFin));
            Assert.Equal((H(desde), H(hasta, diasHasta)), (escala.Desde, escala.Hasta));
            Assert.Equal(H(inicio), escala.Hora(escala.Posicion(H(inicio))));
        }

        [Fact]
        public void Las_marcas_no_se_juntan()
        {
            var escala = EscalaTiempos.Para(H("9:30"), H("11:05"));
            Assert.Equal(11, escala.Marcas(1184).Count);
            Assert.Equal(H("9:15"), escala.Marcas(1184)[1]);

            foreach (int dias in new[] { 0, 1, 5, 400, 20000 })
            {
                foreach (double ancho in new[] { 150.0, 700, 1184 })
                {
                    escala = EscalaTiempos.Para(H("9:30"), H("11:05", dias));
                    var x = escala.Marcas(ancho).Select(m => escala.Posicion(m) * ancho).ToList();
                    Assert.All(x.Zip(x.Skip(1)), par => Assert.True(par.Second - par.First >= 45.9));
                }
            }
        }
    }
}
