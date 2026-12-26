using ContadorAsesoria.Model;
using System.Linq;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public sealed class BuscadorTests
    {
        private static readonly Tipo[] Todos = new[]
        {
            ("EST", "Estanco Alameda"), ("AGR", "Agrícola Montenegro"), ("PEÑ", "Construcciones Peñalver"),
            ("GES", "Gestora Costa Norte"), ("CONS", "Consulta"), ("CON", "Nóminas"), ("SL", "Óptica (Ñu) S.L.")
        }.Select(x => new Tipo { Abreviatura = x.Item1, Nombre = x.Item2 }).ToArray();

        private static string Buscar(string texto) =>
            string.Join(" ", Buscador.Filtrar(Todos, texto).Select(x => x.Abreviatura));

        [Theory]
        [InlineData("", "EST AGR PEÑ GES CONS CON SL")]
        [InlineData("  ", "EST AGR PEÑ GES CONS CON SL")]
        [InlineData("co", "PEÑ GES CONS CON EST AGR")]      // antes lo que empieza una palabra
        [InlineData("con", "CON PEÑ CONS")]                 // la abreviatura exacta, la primera
        [InlineData("AGRICOLA", "AGR")]
        [InlineData("agrícóla ", "AGR")]
        [InlineData("penalver", "PEÑ")]
        [InlineData("costa norte", "GES")]
        [InlineData("nu", "SL")]
        [InlineData("zzz", "")]
        public void Filtra_y_ordena(string texto, string esperado) => Assert.Equal(esperado, Buscar(texto));

        [Theory]
        [InlineData("Agrícola Montenegro", "ico", "íco")]
        [InlineData("Estanco Comidas", "co", "Co")]         // mejor la que empieza una palabra
        [InlineData("Construcciones Peñalver", "PENA", "Peña")]
        [InlineData("Muñoz", "noz", "ñoz")]                  // con la tilde en una letra aparte
        [InlineData("Gestora", "", null)]
        [InlineData("Gestora", "GES 1", null)]
        [InlineData(null, "a", null)]
        public void Resalta_las_letras_del_nombre_original(string? nombre, string texto, string? esperado)
        {
            var c = Buscador.Coincidencia(nombre, texto);
            Assert.Equal(esperado, c == null ? null : nombre!.Substring(c.Value.Inicio, c.Value.Longitud));
        }
    }
}
