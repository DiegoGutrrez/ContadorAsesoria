using ContadorAsesoria.Services;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public sealed class ActualizadorTests : IDisposable
    {
        private const string Url = "https://github.com/DiegoGutrrez/ContadorAsesoria/releases/download/v1.2.3/ContadorAsesoria.exe";
        private static readonly string Huella = new string('a', 64);
        private readonly string _carpeta = Directory.CreateTempSubdirectory("contador").FullName;

        public void Dispose() => Directory.Delete(_carpeta, recursive: true);

        private static string Json(string etiqueta, string nombre, string url, string digest) =>
            $$"""{"tag_name":"{{etiqueta}}","assets":[{"name":"notas.txt"},{"name":"{{nombre}}","browser_download_url":"{{url}}","digest":"{{digest}}"}]}""";

        [Fact]
        public void Lee_una_release_valida()
        {
            var release = Actualizador.LeerRelease(Json("v1.2.3", "ContadorAsesoria.exe", Url, "sha256:" + Huella));
            Assert.Equal(new Actualizador.Release(new Version(1, 2, 3), Url, Huella), release);
        }

        [Fact]
        public void Rechaza_releases_incompletas_o_de_otro_origen()
        {
            Assert.Null(Actualizador.LeerRelease(Json("beta", "ContadorAsesoria.exe", Url, "sha256:" + Huella)));
            Assert.Null(Actualizador.LeerRelease(Json("v1.2.3", "otro.exe", Url, "sha256:" + Huella)));
            Assert.Null(Actualizador.LeerRelease(Json("v1.2.3", "ContadorAsesoria.exe", "https://ejemplo.com/ContadorAsesoria.exe", "sha256:" + Huella)));
            Assert.Null(Actualizador.LeerRelease(Json("v1.2.3", "ContadorAsesoria.exe", Url, "")));
            Assert.Null(Actualizador.LeerRelease("""{"tag_name":"v1.2.3"}"""));
        }

        [Fact]
        public async Task Comprueba_la_huella()
        {
            string ruta = Path.Combine(_carpeta, "a.exe");
            File.WriteAllText(ruta, "contenido");
            string correcta = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ruta))).ToLowerInvariant();
            Assert.True(await Actualizador.HuellaCorrectaAsync(ruta, correcta));
            Assert.False(await Actualizador.HuellaCorrectaAsync(ruta, Huella));
        }

        [Fact]
        public void Sustituye_el_ejecutable_y_no_toca_configuracion_ni_datos()
        {
            string instalado = Path.Combine(_carpeta, "ContadorAsesoria.exe");
            string nuevo = Path.Combine(_carpeta, "descarga.exe");
            string config = Path.Combine(_carpeta, "appsettings.json");
            File.WriteAllText(instalado, "v1");
            File.WriteAllText(nuevo, "v2");
            File.WriteAllText(config, "mia");

            Actualizador.Sustituir(nuevo, instalado);
            Actualizador.Sustituir(nuevo, instalado); // la segunda vez ya existe ".anterior"

            Assert.Equal("v2", File.ReadAllText(instalado));
            Assert.Equal("mia", File.ReadAllText(config));
        }

        [Fact]
        public void En_desarrollo_no_se_actualiza() => Assert.False(Actualizador.PuedeActualizarse);
    }
}
