using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views.Configuracion;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>La búsqueda de versiones nuevas, con un GitHub simulado, y su aviso.</summary>
    [Collection("Gestión en curso")]
    public sealed class ActualizadorTests : PruebaDeInterfaz, IDisposable
    {
        private const string Descargas = "https://github.com/DiegoGutrrez/ContadorAsesoria/releases/download/";
        private static readonly byte[] Contenido = { 1, 2, 3, 4 };
        private static readonly string Huella = Convert.ToHexString(SHA256.HashData(Contenido)).ToLowerInvariant();

        private readonly HttpClient _httpAnterior = Actualizador.Http;
        private readonly string _carpetaAnterior = Actualizador.Carpeta;
        private readonly GitHub _gitHub = new();

        private string Actualizaciones => Path.Combine(Carpeta, "actualizaciones");

        public ActualizadorTests(ITestOutputHelper salida) : base(salida)
        {
            Actualizador.Http = new HttpClient(_gitHub);
            Actualizador.Carpeta = Actualizaciones;
        }

        void IDisposable.Dispose()
        {
            Actualizador.Http = _httpAnterior;
            Actualizador.Carpeta = _carpetaAnterior;
            Actualizador.Instalado = false;
            Dispose();
        }

        private sealed class GitHub : HttpMessageHandler
        {
            public string? Json = Release("v99.1");
            public int Bajadas;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken cancelar)
            {
                if (Json == null)
                    throw new HttpRequestException("Sin conexión");

                bool esApi = peticion.RequestUri!.Host == "api.github.com";
                if (!esApi)
                    Bajadas++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = esApi ? new StringContent(Json) : new ByteArrayContent(Contenido)
                });
            }
        }

        private static string Release(string etiqueta, string nombre = Actualizador.NombreInstalador, string? url = null, string? huella = null) =>
            $$"""{"tag_name":"{{etiqueta}}","assets":[{"name":"notas.txt"},{"name":"{{nombre}}","browser_download_url":"{{url ?? Descargas + etiqueta + "/" + nombre}}","digest":"{{huella ?? "sha256:" + Huella}}"}]}""";

        // ------------------------------------------------------------
        //  Buscar y descargar
        // ------------------------------------------------------------

        [Fact]
        public void Lee_una_release_valida()
        {
            Assert.Equal(new Actualizador.Release(new Version(1, 5, 0), Descargas + "v1.5/" + Actualizador.NombreInstalador, Huella),
                Actualizador.LeerRelease(Release("v1.5")));
        }

        [Fact]
        public void Rechaza_releases_incompletas_o_de_otro_sitio()
        {
            Assert.Null(Actualizador.LeerRelease(Release("beta")));
            Assert.Null(Actualizador.LeerRelease(Release("v1.5.0", nombre: "otro.exe")));
            Assert.Null(Actualizador.LeerRelease(Release("v1.5.0", url: "https://ejemplo.com/" + Actualizador.NombreInstalador)));
            Assert.Null(Actualizador.LeerRelease(Release("v1.5.0", huella: "")));
            Assert.Null(Actualizador.LeerRelease("""{"tag_name":"v1.5.0"}"""));
        }

        [Fact]
        public async Task Descarga_la_version_nueva_una_sola_vez()
        {
            Assert.Equal(Actualizador.Resultado.Descargada, await Actualizador.ComprobarAsync());
            Assert.Equal(Actualizador.Resultado.Descargada, await Actualizador.ComprobarAsync());

            Assert.Equal(new Version(99, 1, 0), Actualizador.VersionPendiente);
            Assert.Equal(1, _gitHub.Bajadas);
            Assert.Equal(Contenido, File.ReadAllBytes(Assert.Single(Directory.GetFiles(Actualizaciones))));
        }

        [Fact]
        public async Task Con_la_ultima_version_borra_lo_descargado()
        {
            await Actualizador.ComprobarAsync();
            _gitHub.Json = Release("v" + Actualizador.VersionActual);

            Assert.Equal(Actualizador.Resultado.AlDia, await Actualizador.ComprobarAsync());
            Assert.Null(Actualizador.VersionPendiente);
            Assert.Empty(Directory.GetFiles(Actualizaciones));
        }

        [Fact]
        public async Task Una_descarga_dañada_no_se_ofrece()
        {
            _gitHub.Json = Release("v99.2", huella: "sha256:" + new string('a', 64));

            Assert.Equal(Actualizador.Resultado.Error, await Actualizador.ComprobarAsync());
            Assert.Empty(Directory.GetFiles(Actualizaciones));
        }

        [Fact]
        public async Task Sin_conexion_no_falla()
        {
            _gitHub.Json = null;
            Assert.Equal(Actualizador.Resultado.Error, await Actualizador.ComprobarAsync());
        }

        // ------------------------------------------------------------
        //  Aviso
        // ------------------------------------------------------------

        [Fact]
        public void El_aviso_pregunta_antes_de_instalar_y_se_puede_dejar_para_luego() => EnHiloDeInterfaz(() =>
        {
            Actualizador.Instalado = true;
            CrearDatosDelDiseño(DateTime.Today);
            Configurar();
            var ventana = AbrirVentana(1280, 850);
            var aviso = ventana.AvisoActualizacion;
            Assert.False(aviso.IsVisible);

            aviso.BuscarPeriodicamente();
            Esperar(() => aviso.IsVisible);
            Assert.Equal("Versión 99.1.0 disponible", ((TextBlock)aviso.FindName("VersionText")).Text);
            Capturar(ventana, "Aviso-actualizacion");

            Contestar(() => Invocar(aviso, "InstalarBtn_Click", null, null), "NoBtn_Click", "Aviso-actualizacion-pregunta");
            Assert.True(aviso.IsVisible);

            // Si Windows no deja abrir el instalador, se explica y el programa sigue abierto.
            foreach (var archivo in Directory.GetFiles(Actualizaciones))
                File.Delete(archivo);
            MensajeEsperado = "No se ha podido instalar la versión nueva | Windows no ha dejado abrir el instalador.";
            Contestar(() => Invocar(aviso, "InstalarBtn_Click", null, null), "SiBtn_Click");
            Assert.True(ventana.IsVisible);

            // Con la ✕ no vuelve a salir solo, pero sí si se busca desde Configuración.
            Invocar(aviso, "AhoraNoBtn_Click", null, null);
            Assert.False(aviso.IsVisible);
            Hacer(aviso.BuscarAsync());
            Assert.False(aviso.IsVisible);

            Invocar(ventana, "ConfiguracionMenuItem_Click", null, null);
            Vaciar();
            var configuracion = Campo<ConfiguracionUserControl>(ventana, "configuracionUserControl");
            Invocar(configuracion, "buscarActualizacionBtn_Click", null, null);
            Esperar(() => aviso.IsVisible);
            Vaciar();
            Assert.StartsWith("Versión 99.1.0 lista", ((TextBlock)configuracion.FindName("actualizacionText")).Text);
            Capturar(ventana, "Aviso-actualizacion-configuracion");
        });

        [Fact]
        public void Sin_instalador_no_busca_nada() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar();
            var ventana = AbrirVentana(1280, 850);
            ventana.AvisoActualizacion.BuscarPeriodicamente();
            Invocar(ventana, "ConfiguracionMenuItem_Click", null, null);
            Vaciar();

            Assert.False(ventana.AvisoActualizacion.IsVisible);
            Assert.False(((Button)Campo<ConfiguracionUserControl>(ventana, "configuracionUserControl").FindName("buscarActualizacionBtn")).IsVisible);
            Assert.False(Directory.Exists(Actualizaciones));
        });

        private static void Hacer(Task tarea) => Esperar(() => tarea.IsCompleted);
    }
}
