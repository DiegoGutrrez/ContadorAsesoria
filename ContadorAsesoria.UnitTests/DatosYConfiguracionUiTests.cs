using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views.Configuracion;
using ContadorAsesoria.Views.Datos;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Las vistas Configuración y Datos.</summary>
    [Collection("Gestión en curso")]
    public sealed class DatosYConfiguracionUiTests : PruebaDeInterfaz
    {
        public DatosYConfiguracionUiTests(ITestOutputHelper salida) : base(salida) { }

        private string Empresas => Path.Combine(Carpeta, "empresas.txt");
        private string Tipos => Path.Combine(Carpeta, "tipos.txt");

        private static readonly string[] Posiciones =
            { "arriba izquierda", "arriba centro", "arriba derecha", "abajo izquierda", "abajo centro", "abajo derecha" };

        // ------------------------------------------------------------
        //  Configuración
        // ------------------------------------------------------------

        [Fact]
        public void Cada_tamaño_y_posicion_se_guarda_con_su_numero() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar(c => c.ventana_flotante = true);
            var ventana = AbrirVentana(1280, 900);
            var vista = Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem_Click");
            var tamaños = Campo<RadioButton[]>(vista, "_tamaños");
            var posiciones = Campo<RadioButton[]>(vista, "_posiciones");
            var guardar = Control<Button>(vista, "guardarBtn");
            var titulo = Control<TextBlock>(vista, "posicionText");
            var miniaturas = new[] { (58.0, 26.0), (112.0, 26.0), (112.0, 58.0) };

            for (int i = 1; i <= 6; i++)
            {
                (int tamaño, int posicion) = (i % 3, i % 6);
                tamaños[tamaño].IsChecked = true;
                posiciones[posicion].IsChecked = true;
                Vaciar();

                Assert.True(guardar.IsEnabled);
                Assert.Equal("Posición: " + Posiciones[posicion], titulo.Text);
                foreach (var (opcion, n) in posiciones.Select((o, n) => (o, n)))
                {
                    var miniatura = (Viewbox)opcion.Template.FindName("Miniatura", opcion);
                    Assert.Equal(n == posicion, miniatura.IsVisible);
                    if (n == posicion)
                        Assert.Equal(miniaturas[tamaño], (((Border)miniatura.Child).ActualWidth, ((Border)miniatura.Child).ActualHeight));
                }

                Invocar(vista, "SaveConfiguration");
                string json = File.ReadAllText(Archivos.RutaConfiguracion);
                Assert.Contains($"\"tamaño_gestion_en_curso\":{tamaño},", json);
                Assert.Contains($"\"posicion_gestion_en_curso\":{posicion},", json);
                Assert.False(guardar.IsEnabled);
            }

            // Sin ventana flotante el dibujo se oculta, pero la posición se conserva.
            posiciones[4].IsChecked = true;
            Invocar(vista, "SaveConfiguration");
            Control<CheckBox>(vista, "VentanaFlotanteCB").IsChecked = false;
            Vaciar();
            Assert.False(Control<StackPanel>(vista, "posicionPanel").IsVisible);
            Invocar(vista, "SaveConfiguration");
            string guardado = File.ReadAllText(Archivos.RutaConfiguracion);
            Assert.Contains("\"ventana_flotante\":false", guardado);
            Assert.Contains("\"posicion_gestion_en_curso\":4,", guardado);

            Control<CheckBox>(vista, "VentanaFlotanteCB").IsChecked = true;
            Invocar(vista, "restablecerBtn_Click", null, null);
            Vaciar();
            Assert.False(Control<StackPanel>(vista, "posicionPanel").IsVisible);
            Assert.False(guardar.IsEnabled);
            ventana.Close();
        });

        [Fact]
        public void Un_valor_fuera_de_rango_no_marca_nada_ni_se_pierde() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar(c =>
            {
                c.ventana_flotante = true;
                c.tamaño_gestion_en_curso = 7;
                c.posicion_gestion_en_curso = -3;
            });
            var ventana = AbrirVentana(1280, 900);
            var vista = Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem_Click");
            var tamaños = Campo<RadioButton[]>(vista, "_tamaños");
            var posiciones = Campo<RadioButton[]>(vista, "_posiciones");
            var guardar = Control<Button>(vista, "guardarBtn");

            Assert.DoesNotContain(tamaños.Concat(posiciones), o => o.IsChecked == true);
            Assert.Equal("Posición", Control<TextBlock>(vista, "posicionText").Text);
            Assert.False(guardar.IsEnabled);

            Control<TextBox>(vista, "usuarioTB").Text = "Marta";
            Invocar(vista, "SaveConfiguration");
            string json = File.ReadAllText(Archivos.RutaConfiguracion);
            Assert.Contains("\"tamaño_gestion_en_curso\":7,", json);
            Assert.Contains("\"posicion_gestion_en_curso\":-3,", json);

            posiciones[2].IsChecked = true;
            Assert.True(guardar.IsEnabled);
            Invocar(vista, "SaveConfiguration");
            Assert.Contains("\"posicion_gestion_en_curso\":2,", File.ReadAllText(Archivos.RutaConfiguracion));
            ventana.Close();
        });

        [Fact]
        public void Capturas_de_configuracion() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar(c =>
            {
                c.usuario = "Marta";
                c.ventana_flotante = true;
                c.tamaño_gestion_en_curso = 1;
                c.posicion_gestion_en_curso = 5;
                c.minutos_inactividad = 15;
                c.gestiones_recientes = 5;
            });
            // 1280 x 850 por dentro, como las capturas del diseño.
            var ventana = AbrirVentana(1296, 889);
            Global.GlobalConfiguration.ruta_archivo_resultados = "datos/resultados.txt";
            Global.GlobalConfiguration.ruta_archivo_empresas = "datos/empresas.txt";
            Global.GlobalConfiguration.ruta_archivo_tipos = "datos/tipos.txt";
            var vista = Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem_Click");
            var pagina = Control<ScrollViewer>(vista, "PageScrollViewer");
            Assert.Equal(0, pagina.ScrollableHeight);
            Capturar(ventana, "conf_diseño");

            Campo<RadioButton[]>(vista, "_tamaños")[2].IsChecked = true;
            Campo<RadioButton[]>(vista, "_posiciones")[0].IsChecked = true;
            Capturar(ventana, "conf_grande_arriba");

            // El ancho justo para las dos columnas, el de la prueba estrecha y el mínimo de la ventana.
            foreach (var ancho in new[] { 1002, 700, 650 })
            {
                (ventana.Width, ventana.Height) = (ancho, 700);
                Vaciar();
                Assert.True(pagina.ScrollableHeight > 0);
                Capturar(ventana, $"conf_{ancho}");
                pagina.ScrollToEnd();
                Capturar(ventana, $"conf_{ancho}_abajo");
                pagina.ScrollToTop();
            }

            ventana.Close();
        });

        // ------------------------------------------------------------
        //  Datos
        // ------------------------------------------------------------

        [Fact]
        public void Añadir_modificar_y_eliminar_una_empresa() => EnHiloDeInterfaz(() =>
        {
            var (ventana, vista) = AbrirDatos();
            var lista = Control<ListaCatalogo>(vista, "lista");
            var buscar = Control<TextBox>(vista, "buscarTB");
            var titulo = Control<TextBlock>(vista, "tituloText");

            buscar.Text = "del";
            Escribir(vista, " alf ", " Alfa ", " B1 ");
            Invocar(vista, "AnadirBtn_Click", null, null);
            AssertArchivo(Empresas, "ALF\tAlfa\tB1", "BBB\tBeta\tB2", "DDD\tDelta\tB4");
            Assert.Equal(("Alfa", "Alfa", ""), (titulo.Text, lista.Elegido?.Nombre, buscar.Text));
            AssertFicha(vista, "ALF", "Alfa", "B1");

            Escribir(vista, "zz", "Zeta", "B1");
            Invocar(vista, "GuardarBtn_Click", null, null);
            AssertArchivo(Empresas, "BBB\tBeta\tB2", "DDD\tDelta\tB4", "ZZ\tZeta\tB1");
            Assert.Equal(("Zeta", "ZZ"), (titulo.Text, lista.Elegido?.Abreviatura));
            Assert.False(Control<Button>(vista, "guardarBtn").IsEnabled);
            Assert.Contains(Global.EmpresasGlobal, e => e.Nombre == "Zeta");

            // La pregunta sale en el sitio del botón y "No" la quita.
            var (eliminar, confirmar) = (Control<Button>(vista, "eliminarBtn"), Control<StackPanel>(vista, "confirmarPanel"));
            Invocar(vista, "EliminarBtn_Click", null, null);
            Vaciar();
            Assert.Equal((false, true), (eliminar.IsVisible, confirmar.IsVisible));
            Capturar(ventana, "datos_confirmar");
            Invocar(vista, "NoEliminarBtn_Click", null, null);
            Vaciar();
            Assert.Equal((true, false), (eliminar.IsVisible, confirmar.IsVisible));

            Invocar(vista, "EliminarBtn_Click", null, null);
            Invocar(vista, "SiEliminarBtn_Click", null, null);
            AssertArchivo(Empresas, "BBB\tBeta\tB2", "DDD\tDelta\tB4");
            Assert.Null(lista.Elegido);
            Assert.Equal("Empresa nueva", titulo.Text);
            AssertFicha(vista, "", "", "");
            ventana.Close();
        });

        [Fact]
        public void Añadir_modificar_y_eliminar_un_tipo() => EnHiloDeInterfaz(() =>
        {
            var (ventana, vista) = AbrirDatos();
            Control<RadioButton>(vista, "tiposRB").IsChecked = true;
            var lista = Control<ListaCatalogo>(vista, "lista");
            Assert.False(Control<StackPanel>(vista, "nifPanel").IsVisible);
            Assert.False(lista.MostrarNif);
            Assert.Equal(("Tipo nuevo", "Nuevo"),
                (Control<TextBlock>(vista, "tituloText").Text, Control<Button>(vista, "nuevaBtn").Content));

            // Los tipos no se ordenan.
            Escribir(vista, "con", "Consulta");
            Invocar(vista, "AnadirBtn_Click", null, null);
            AssertArchivo(Tipos, "REN\tRenta", "ALT\tAltas", "CON\tConsulta");
            Assert.Equal("Consulta", lista.Elegido?.Nombre);

            lista.SelectedIndex = 0;
            Escribir(vista, "REN", "Renta anual");
            Invocar(vista, "GuardarBtn_Click", null, null);
            AssertArchivo(Tipos, "REN\tRenta anual", "ALT\tAltas", "CON\tConsulta");
            Assert.Equal("Renta anual", lista.Elegido?.Nombre);

            Invocar(vista, "EliminarBtn_Click", null, null);
            Invocar(vista, "SiEliminarBtn_Click", null, null);
            AssertArchivo(Tipos, "ALT\tAltas", "CON\tConsulta");
            Assert.Null(lista.Elegido);
            AssertArchivo(Empresas, "DDD\tDelta\tB4", "BBB\tBeta\tB2");
            ventana.Close();
        });

        [Fact]
        public void Los_repetidos_y_vacios_se_avisan_en_la_ficha() => EnHiloDeInterfaz(() =>
        {
            var (ventana, vista) = AbrirDatos();
            var aviso = Control<TextBlock>(vista, "avisoText");
            var lista = Control<ListaCatalogo>(vista, "lista");
            void Probar(string boton, string mensaje, params string[] campos)
            {
                Escribir(vista, campos);
                Assert.Equal("", aviso.Text);
                Invocar(vista, boton, null, null);
                Assert.Equal(mensaje, aviso.Text);
                AssertArchivo(Empresas, "DDD\tDelta\tB4", "BBB\tBeta\tB2");
                AssertArchivo(Tipos, "REN\tRenta", "ALT\tAltas");
            }

            Probar("AnadirBtn_Click", "La abreviatura está repetida.", "bbb", "Otra", "B9");
            Probar("AnadirBtn_Click", "El nombre está repetido.", "OTR", "DELTA", "B9");
            Probar("AnadirBtn_Click", "El NIF está repetido.", "OTR", "Otra", "b2");
            Capturar(ventana, "datos_repetido");

            lista.Elegido = lista.PorNombre("Beta");
            Probar("GuardarBtn_Click", "El nombre está repetido.", "BBB", "delta", "B2");
            Probar("GuardarBtn_Click", "Rellene la abreviatura, el nombre y el NIF.", "BBB", "  ", "B2");

            Control<RadioButton>(vista, "tiposRB").IsChecked = true;
            Assert.Equal("", aviso.Text);
            Probar("AnadirBtn_Click", "La abreviatura está repetida.", "alt", "Otro");
            Probar("AnadirBtn_Click", "El nombre está repetido.", "OTR", "renta");
            lista.Elegido = lista.PorNombre("Renta");
            Probar("GuardarBtn_Click", "Rellene la abreviatura y el nombre.", "", "Renta");
            ventana.Close();
        });

        [Fact]
        public void Buscar_y_recargar_no_pierde_lo_que_se_esta_escribiendo() => EnHiloDeInterfaz(() =>
        {
            var (ventana, vista) = AbrirDatos();
            var lista = Control<ListaCatalogo>(vista, "lista");
            var buscar = Control<TextBox>(vista, "buscarTB");
            var nombre = Control<TextBox>(vista, "nombreTB");

            lista.Elegido = lista.PorNombre("Beta");
            nombre.Text = "Beta a medias";
            buscar.Text = "zzz";
            Vaciar();
            Assert.Empty(lista.Items);
            Assert.Equal("No hay nada con ese nombre.", lista.TextoVacio);
            Assert.Equal(("Beta", "Beta a medias"), (lista.Elegido?.Nombre, nombre.Text));
            buscar.Text = "del";
            Assert.Single(lista.Items);
            Assert.Equal("Beta a medias", nombre.Text);
            buscar.Text = "";
            Assert.Equal("Beta", ((Empresa)lista.SelectedItem).Nombre);

            // Al volver a la vista, con los archivos igual.
            Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem_Click");
            Ir<DatosView>(ventana, "DatosMenuItem_Click");
            Assert.Equal("Beta a medias", nombre.Text);

            // Lo elegido ha cambiado en el archivo: se muestra lo nuevo.
            Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem_Click");
            File.WriteAllLines(Empresas, new[] { "DDD\tDelta\tB4", "BBB\tBeta Nueva\tB7" });
            File.SetLastWriteTimeUtc(Empresas, DateTime.UtcNow.AddSeconds(5));
            Ir<DatosView>(ventana, "DatosMenuItem_Click");
            AssertFicha(vista, "BBB", "Beta Nueva", "B7");

            // Y si ya no está, la ficha queda para dar de alta.
            Ir<ConfiguracionUserControl>(ventana, "ConfiguracionMenuItem_Click");
            File.WriteAllLines(Empresas, new[] { "DDD\tDelta\tB4" });
            File.SetLastWriteTimeUtc(Empresas, DateTime.UtcNow.AddSeconds(10));
            Ir<DatosView>(ventana, "DatosMenuItem_Click");
            Assert.Null(lista.Elegido);
            AssertFicha(vista, "", "", "");

            // Cambiar de pestaña empieza de cero.
            buscar.Text = "del";
            lista.SelectedIndex = 0;
            Control<RadioButton>(vista, "tiposRB").IsChecked = true;
            Assert.Equal(("", ""), (buscar.Text, nombre.Text));
            Assert.Null(lista.Elegido);
            Assert.Equal(2, lista.Items.Count);

            lista.SelectedIndex = 0;
            Invocar(vista, "NuevaBtn_Click", null, null);
            Assert.Null(lista.Elegido);
            Assert.Equal("", nombre.Text);
            ventana.Close();
        });

        [Fact]
        public void Si_no_se_puede_escribir_no_cambia_nada() => EnHiloDeInterfaz(() =>
        {
            var (ventana, vista) = AbrirDatos();
            var lista = Control<ListaCatalogo>(vista, "lista");
            var beta = DataStore.Instance.Empresas.Single(e => e.Nombre == "Beta");

            // Como con el archivo abierto en otro programa: se puede leer, pero no sustituir.
            using (File.Open(Empresas, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                lista.Elegido = beta;
                Escribir(vista, "BBB", "Beta cambiada", "B2");
                MensajeEsperado = "No se ha podido guardar la empresa | El archivo está abierto en otro programa, como Excel";
                Invocar(vista, "GuardarBtn_Click", null, null);
                Esperar(() => MensajeEsperado == null);
                Assert.Equal("Beta", beta.Nombre);
                Assert.Equal("Beta", lista.Elegido?.Nombre);
                AssertFicha(vista, "BBB", "Beta cambiada", "B2");
                Assert.True(Control<Button>(vista, "guardarBtn").IsEnabled);

                lista.Elegido = null;
                Escribir(vista, "ALF", "Alfa", "B1");
                MensajeEsperado = "No se ha podido guardar la empresa | El archivo está abierto en otro programa, como Excel";
                Invocar(vista, "AnadirBtn_Click", null, null);
                Esperar(() => MensajeEsperado == null);
                Assert.Null(lista.Elegido);
                AssertFicha(vista, "ALF", "Alfa", "B1");
            }

            AssertArchivo(Empresas, "DDD\tDelta\tB4", "BBB\tBeta\tB2");
            Invocar(vista, "AnadirBtn_Click", null, null);
            AssertArchivo(Empresas, "ALF\tAlfa\tB1", "BBB\tBeta\tB2", "DDD\tDelta\tB4");
            ventana.Close();
        });

        [Fact]
        public void Capturas_de_datos() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(DateTime.Today);
            Configurar(c => c.usuario = "Marta");
            var ventana = AbrirVentana(1296, 889);
            var vista = Ir<DatosView>(ventana, "DatosMenuItem_Click");
            var lista = Control<ListaCatalogo>(vista, "lista");
            var pagina = Control<ScrollViewer>(vista, "PageScrollViewer");

            lista.Elegido = lista.PorNombre("Construcciones Peñalver");
            Vaciar();
            Assert.Equal(0, pagina.ScrollableHeight);
            Assert.InRange(lista.ActualHeight, 590, 640);
            Capturar(ventana, "datos_diseño");

            Control<RadioButton>(vista, "tiposRB").IsChecked = true;
            Capturar(ventana, "datos_tipos");
            Control<RadioButton>(vista, "empresasRB").IsChecked = true;

            (ventana.Width, ventana.Height) = (700, 700);
            Vaciar();
            lista.Elegido = lista.PorNombre("Construcciones Peñalver");
            Vaciar();
            // La ficha baja y se desplaza la página.
            Assert.True(pagina.ScrollableHeight > 0);
            Assert.True(Arriba(Control<TextBlock>(vista, "tituloText"), vista) > Arriba(lista, vista) + lista.ActualHeight);
            Assert.True(lista.ActualHeight >= 300);
            Capturar(ventana, "datos_700");
            pagina.ScrollToEnd();
            Capturar(ventana, "datos_700_abajo");
            pagina.ScrollToTop();

            // En una ventana baja la lista no pasa de su mínimo.
            (ventana.Width, ventana.Height) = (1296, 450);
            Vaciar();
            Assert.Equal(300, lista.ActualHeight);
            Capturar(ventana, "datos_baja");
            ventana.Close();
        });

        [Fact]
        public void Datos_con_nombres_largos_listas_vacias_y_muchas_empresas() => EnHiloDeInterfaz(() =>
        {
            string largo = "Asociación de propietarios y arrendatarios de locales comerciales del polígono industrial La Vega de San Cristóbal";
            File.WriteAllLines(Empresas, Enumerable.Range(1, 400).Select(i => $"E{i:000}\tEmpresa Ejemplo {i:000} SL\tB{i:00000000}")
                .Prepend($"ABCDEFGHIJ\t{largo}\t12345678901234567890").Prepend($"SINESPACIO\t{new string('M', 100)}\tB0"));
            File.WriteAllText(Tipos, "");
            Configurar();
            var ventana = AbrirVentana(1296, 889);
            var vista = Ir<DatosView>(ventana, "DatosMenuItem_Click");
            var lista = Control<ListaCatalogo>(vista, "lista");
            var pagina = Control<ScrollViewer>(vista, "PageScrollViewer");

            Assert.Equal(402, lista.Items.Count);
            Assert.InRange(Contar<ListBoxItem>(lista), 1, 60);
            lista.Elegido = lista.PorNombre(largo);
            Vaciar();
            Capturar(ventana, "datos_largo");
            lista.Elegido = lista.PorNombre(new string('M', 100));
            Vaciar();
            Capturar(ventana, "datos_largo_sin_espacios");
            (ventana.Width, ventana.Height) = (700, 700);
            Vaciar();
            Capturar(ventana, "datos_largo_700");
            Assert.Equal(0, pagina.ScrollableWidth);
            (ventana.Width, ventana.Height) = (1296, 889);

            Medir("buscar entre 400", 500, () => { Control<TextBox>(vista, "buscarTB").Text = "ejemplo 39"; Vaciar(); return 0; });
            Assert.Equal(10, lista.Items.Count);
            Capturar(ventana, "datos_400_buscando");

            Control<RadioButton>(vista, "tiposRB").IsChecked = true;
            Vaciar();
            Assert.Empty(lista.Items);
            Assert.Equal("Todavía no hay tipos.", lista.TextoVacio);
            Capturar(ventana, "datos_vacio");
            ventana.Close();
        });

        // ------------------------------------------------------------
        //  Utilidades
        // ------------------------------------------------------------

        /// <summary>Dos empresas y dos tipos, sin ordenar.</summary>
        private (MainWindow, DatosView) AbrirDatos()
        {
            File.WriteAllLines(Empresas, new[] { "DDD\tDelta\tB4", "BBB\tBeta\tB2" });
            File.WriteAllLines(Tipos, new[] { "REN\tRenta", "ALT\tAltas" });
            Configurar();
            var ventana = AbrirVentana(1280, 900);
            return (ventana, Ir<DatosView>(ventana, "DatosMenuItem_Click"));
        }

        private static T Ir<T>(MainWindow ventana, string metodo) where T : class
        {
            Invocar(ventana, metodo, null, null);
            Vaciar();
            return Campo<T>(ventana, "_vistaActual");
        }

        private static T Control<T>(FrameworkElement vista, string nombre) where T : class =>
            Assert.IsAssignableFrom<T>(vista.FindName(nombre));

        /// <summary>Abreviatura, nombre y NIF, en ese orden.</summary>
        private static void Escribir(DatosView vista, params string[] campos)
        {
            string[] nombres = { "abrevTB", "nombreTB", "nifTB" };
            for (int i = 0; i < campos.Length; i++)
                Control<TextBox>(vista, nombres[i]).Text = campos[i];
        }

        private static void AssertFicha(DatosView vista, string abreviatura, string nombre, string nif) =>
            Assert.Equal((abreviatura, nombre, nif), (Control<TextBox>(vista, "abrevTB").Text,
                Control<TextBox>(vista, "nombreTB").Text, Control<TextBox>(vista, "nifTB").Text));

        private static void AssertArchivo(string ruta, params string[] lineas) =>
            Assert.Equal(string.Concat(lineas.Select(l => l + Environment.NewLine)), File.ReadAllText(ruta));

        private static double Arriba(UIElement elemento, UIElement vista) => elemento.TranslatePoint(default, vista).Y;

        private static int Contar<T>(DependencyObject raiz) =>
            Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
                .Select(i => VisualTreeHelper.GetChild(raiz, i))
                .Sum(hijo => (hijo is T ? 1 : 0) + Contar<T>(hijo));
    }
}
