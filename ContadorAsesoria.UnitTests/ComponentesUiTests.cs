using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Los controles que comparten varias vistas, sueltos en una ventana.</summary>
    [Collection("Gestión en curso")]
    public sealed class ComponentesUiTests : PruebaDeInterfaz
    {
        public ComponentesUiTests(ITestOutputHelper salida) : base(salida) { }

        private static Window Mostrar(FrameworkElement contenido, double ancho = 1280, double alto = 400)
        {
            var ventana = new Window
            {
                Left = -20000, Top = 0, Width = ancho, Height = alto, ShowInTaskbar = false, ShowActivated = false,
                Background = Brushes.White, FontFamily = (FontFamily)Application.Current.FindResource("FuenteApp"),
                Content = new Border { Background = Brushes.White, Padding = new Thickness(32), Child = contenido }
            };
            ventana.Show();
            Vaciar();
            return ventana;
        }

        [Fact]
        public void La_letra_esta_incrustada_con_todos_sus_grosores() => EnHiloDeInterfaz(() =>
        {
            var fuente = (FontFamily)Application.Current.FindResource("FuenteApp");
            foreach (var grosor in new[] { FontWeights.Normal, FontWeights.Medium, FontWeights.SemiBold, FontWeights.Bold, FontWeights.ExtraBold })
            {
                Assert.True(new Typeface(fuente, FontStyles.Normal, grosor, FontStretches.Normal).TryGetGlyphTypeface(out var letra));
                Assert.Equal((grosor, StyleSimulations.None), (letra.Weight, letra.StyleSimulations));
                Assert.Contains("Hanken", letra.Win32FamilyNames.Values.First());
            }
        });

        [Fact]
        public void Regla_de_tiempos() => EnHiloDeInterfaz(() =>
        {
            var dia = new DateTime(2026, 12, 22);
            DateTime H(double horas) => dia.AddHours(horas);
            var gestion = new Gestion
            {
                FechaInicio = H(9.5), FechaFin = H(11).AddMinutes(5), TiempoTotal = "01:13:00", Cobrar = true,
                Pausas = new List<Pausa> { new() { FechaInicio = H(10).AddMinutes(10), FechaFin = H(10).AddMinutes(32) } }
            };
            var regla = new ReglaTiempos { MostrarCabecera = true, Pie = new Button { Content = "Eliminar gestión", Style = (Style)Application.Current.FindResource("DangerButtonStyle") } };
            regla.Cargar(gestion);
            int cambios = 0;
            regla.Cambiado += (_, _) => cambios++;
            var ventana = Mostrar(regla);
            var campos = Campo<List<CampoHora>>(regla, "_campos");
            var asas = (Canvas)regla.FindName("AsasCanvas");
            var error = (TextBlock)regla.FindName("ErrorText");
            double ancho = ((Grid)regla.FindName("Lienzo")).ActualWidth;
            double X(double horas) => (horas - 9) / 2.5 * ancho;     // la regla va de 9:00 a 11:30

            Assert.Equal(new[] { "9:30", "10:10", "10:32", "11:05" }, campos.Select(c => c.Text));
            Assert.Equal("1:13:00", regla.Total);
            Assert.Equal(4, asas.Children.Count);
            Capturar(ventana, "20_regla");

            // Un clic sin mover, aunque no sea en el centro, no cambia nada.
            var fin = regla.Tiempos.Pausas[0].Fin;
            Invocar(regla, "Coger", fin, X(10 + 32 / 60.0) + 7);
            Invocar(regla, "Arrastrar", X(10 + 32 / 60.0) + 7);
            Assert.False(regla.Tiempos.HayCambios);
            var asa = asas.Children[2];
            Invocar(regla, "Arrastrar", X(10 + 40 / 60.0) + 7);
            Capturar(ventana, "21_regla_arrastrando");
            Assert.Equal("10:40", campos[2].Text);
            Assert.Same(asa, asas.Children[2]);
            Invocar(regla, "Soltar");
            Assert.Equal("1:05:00", regla.Total);
            Assert.True(cambios > 0);

            // Lo escrito manda aunque esté mal: se explica y la regla vuelve al corregirlo.
            campos[2].Text = "12:00";
            Assert.Equal("–", regla.Total);
            Assert.True(error.IsVisible);
            Assert.Empty(asas.Children);
            Capturar(ventana, "22_regla_error");
            campos[2].Text = "1";
            Assert.True(campos[2].Incorrecta);
            campos[2].Text = "10:32:30";
            Assert.False(error.IsVisible);
            Assert.Equal(4, asas.Children.Count);

            for (int i = 0; i < 4; i++)
                Invocar(regla, "AñadirPausa_Click", null, null);
            Vaciar();
            Assert.Equal(12, asas.Children.Count);
            Capturar(ventana, "23_regla_cinco_pausas");
            regla.Cobrar = false;
            ventana.Width = 700;
            Vaciar();
            Capturar(ventana, "24_regla_estrecha");

            // De un día para otro y varios días.
            gestion.Pausas.Clear();
            gestion.CambiarTiempos(H(23), H(25), new[] { new Pausa { FechaInicio = H(23.5), FechaFin = H(24.2) } });
            regla.Cargar(gestion);
            ventana.Width = 1280;
            Capturar(ventana, "25_regla_medianoche");
            gestion.CambiarTiempos(H(9), H(80), Array.Empty<Pausa>());
            regla.Cargar(gestion);
            Capturar(ventana, "26_regla_varios_dias");
            regla.Cargar(new Gestion(), dia);
            Capturar(ventana, "27_regla_nueva");
        });

        [Fact]
        public void Lista_de_empresas() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(new DateTime(2026, 12, 22));
            var empresas = Empresa.CargarEmpresasDesdeArchivo(System.IO.Path.Combine(Carpeta, "empresas.txt"));
            var lista = new ListaCatalogo { ConIntro = true, Desmarcable = true, TextoVacio = "No hay ninguna empresa con ese nombre.", Width = 460, Height = 320, MostrarNif = true };
            lista.Cargar(empresas);
            int cambios = 0;
            lista.ElegidoCambiado += (_, _) => cambios++;
            var ventana = Mostrar(lista);
            Assert.Null(lista.Elegido);

            lista.Buscar("co", conservar: false);
            Assert.Equal("CM14 CPN PEÑ GES PEL AGR EST", string.Join(" ", lista.Items.OfType<Empresa>().Select(e => e.Abreviatura)));
            Assert.True(lista.IntroVisible);
            Capturar(ventana, "28_lista_intro");
            lista.SelectedIndex = 2;
            Assert.Equal(("PEÑ", 1, false), (lista.Elegido!.Abreviatura, cambios, lista.IntroVisible));
            Capturar(ventana, "29_lista_elegida");

            // Al modificar, lo elegido se conserva aunque no coincida con lo buscado.
            lista.Buscar("bar", conservar: true);
            Assert.Equal(("PEÑ", 1, null), (lista.Elegido!.Abreviatura, cambios, lista.SelectedItem));
            lista.Buscar("", conservar: true);
            Assert.Same(lista.Elegido, lista.SelectedItem);

            // En Inicio no, y con una sola coincidencia queda elegida.
            lista.Buscar("bar", conservar: false);
            Assert.Equal(("OLI", 2), (lista.Elegido!.Abreviatura, cambios));
            lista.Buscar("zz", conservar: false);
            Assert.Null(lista.Elegido);
            Assert.False(lista.ElegirPrimero());
            Capturar(ventana, "30_lista_vacia");
            lista.Buscar("a", conservar: false);
            Assert.True(lista.ElegirPrimero());
            Assert.Equal("ACD", lista.Elegido!.Abreviatura);

            // Al recargar el catálogo sigue elegida la misma empresa, si aún está.
            lista.Cargar(empresas.Select(e => new Empresa { Abreviatura = e.Abreviatura, Nombre = e.Nombre + "!", NIF = e.NIF }));
            Assert.Equal("Academia Delta!", lista.Elegido!.Nombre);
            lista.Cargar(empresas.Skip(1));
            Assert.Null(lista.Elegido);

            // Con un nombre largo, el NIF sigue a la vista.
            lista.Cargar(empresas.Select((e, i) => new Empresa { Abreviatura = e.Abreviatura, Nombre = e.Nombre + (i == 1 ? " y Asociados, Sociedad Cooperativa Andaluza" : ""), NIF = e.NIF }));
            Capturar(ventana, "31_lista_nombre_largo");
        });
    }
}
