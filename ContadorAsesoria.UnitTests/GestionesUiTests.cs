using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views.Gestiones;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Xunit;
using Xunit.Abstractions;
using Lista = ContadorAsesoria.Views.Gestiones.Gestiones;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>La tabla de gestiones y la pantalla para modificarlas o añadirlas.</summary>
    [Collection("Gestión en curso")]
    public sealed class GestionesUiTests : PruebaDeInterfaz
    {
        /// <summary>El "hoy" de las capturas del diseño.</summary>
        private static readonly DateTime Hoy = new(2026, 12, 22);

        public GestionesUiTests(ITestOutputHelper salida) : base(salida) { }

        [Fact]
        public void Exportar_muestra_todos_los_datos_de_las_elegidas() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar();
            var ventana = AbrirVentana(1296, 939);
            var todas = Gestion.Leer(Resultados, out _);
            var pagina = todas.Skip(7).Take(3).ToList();
            var exportar = new Windows.ExportarGestiones(todas, todas, pagina, new FiltroGestiones { Desde = Hoy, Hasta = Hoy, Cobrar = true }, ventana) { ShowActivated = false };
            exportar.Show();
            Esperar(() => exportar.IsLoaded);

            string Vista() => string.Join("|", Campo<Grid>(exportar, "VistaGrid").Children.OfType<Border>().Select(b => ((TextBlock)b.Child).Text));
            Assert.StartsWith(Gestion.Cabecera.Replace('\t', '|') + "|prueba|1|", Vista());
            Assert.Equal("Filtros: el 22/12/2026, cobrables", Campo<TextBlock>(exportar, "FiltrosText").Text);
            Capturar(exportar, "Exportar");

            Campo<RadioButton>(exportar, "PaginaRB").IsChecked = true;
            Assert.Contains("|22-12-2026 10:10:00 - 22-12-2026 10:32:00", Vista());
            Campo<ScrollViewer>(exportar, "VistaScrollViewer").ScrollToRightEnd();
            Capturar(exportar, "Exportar-pausas");

            Invocar(exportar, "MostrarCopiado", true);
            // La animación dura 350 ms.
            DateTime fin = DateTime.Now.AddMilliseconds(700);
            Esperar(() => DateTime.Now > fin);
            Assert.Equal(1, Campo<ScaleTransform>(exportar, "CopiadoEscala").ScaleX);
            Capturar(exportar, "Exportar-copiado");
            Esperar(() => Campo<StackPanel>(exportar, "CopiarPanel").IsVisible);

            Invocar(exportar, "MostrarGuardado", "Excel", @"C:\Documentos\gestiones 2026-12-22.xlsx");
            Assert.Equal("3 gestiones guardadas en Excel", Campo<TextBlock>(exportar, "HechoText").Text);
            Capturar(exportar, "Exportar-hecho");
            exportar.Close();

            // Siempre más estrecha que la ventana principal.
            ventana.Width = 640;
            Esperar(() => ventana.ActualWidth == 640);
            exportar = new Windows.ExportarGestiones(todas, todas, pagina, new FiltroGestiones(), ventana) { ShowActivated = false };
            exportar.Show();
            Esperar(() => exportar.IsLoaded);
            Assert.Equal(640 * 0.85, Campo<ContentControl>(exportar, "Tarjeta").ActualWidth, 0);
            Capturar(exportar, "Exportar-estrecha");
            exportar.Close();

            ContadorAsesoria.MainWindow.GestionesEvent?.Invoke(ventana, new RoutedEventArgs());
            Vaciar();
            Capturar(ventana, "Gestiones-exportar");
            ventana.Close();
        });

        [Fact]
        public void Exportar_propone_solo_lo_no_exportado_y_avisa_al_cambiar_lo_exportado() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar();
            var ventana = AbrirVentana(1296, 939);
            var todas = Gestion.Leer(Resultados, out _);
            Windows.ExportarGestiones Abrir()
            {
                var exportar = new Windows.ExportarGestiones(todas, Exportadas.SinExportar(Resultados, todas), todas.Take(9).ToList(),
                    new FiltroGestiones(), ventana) { ShowActivated = false };
                exportar.Show();
                Esperar(() => exportar.IsLoaded);
                return exportar;
            }
            RadioButton Opcion(Window exportar, string nombre) => Campo<RadioButton>(exportar, nombre);

            // La primera vez todas son nuevas.
            var exportar = Abrir();
            Assert.False(Opcion(exportar, "NuevasRB").IsVisible);
            Assert.True(Opcion(exportar, "TodasRB").IsChecked);
            Assert.False(Campo<TextBlock>(exportar, "ExportadasText").IsVisible);
            exportar.Close();

            Exportadas.Anotar(Resultados, todas.Take(8), new DateTime(2026, 12, 21, 18, 5, 0));
            exportar = Abrir();
            Assert.True(Opcion(exportar, "NuevasRB").IsChecked);
            Assert.Equal("Solo las no exportadas (3)", Opcion(exportar, "NuevasRB").Content);
            Assert.False(Campo<TextBlock>(exportar, "ExportadasText").IsVisible);
            Capturar(exportar, "Exportar-nuevas");
            Opcion(exportar, "PaginaRB").IsChecked = true;
            Assert.Equal("8 de ellas ya se han exportado antes.", Campo<TextBlock>(exportar, "ExportadasText").Text);

            // Al exportar quedan anotadas, pero en la ventana abierta se puede repetir.
            Opcion(exportar, "NuevasRB").IsChecked = true;
            Invocar(exportar, "AnotarExportadas");
            Assert.Empty(Exportadas.SinExportar(Resultados, todas));
            Assert.True(Opcion(exportar, "NuevasRB").IsChecked);
            exportar.Close();

            exportar = Abrir();
            Assert.False(Opcion(exportar, "NuevasRB").IsEnabled);
            Assert.True(Opcion(exportar, "TodasRB").IsChecked);
            Assert.Equal("Ya se han exportado todas antes.", Campo<TextBlock>(exportar, "ExportadasText").Text);
            Capturar(exportar, "Exportar-ninguna-nueva");
            exportar.Close();

            // Sin cambios no se avisa.
            byte[] antes = File.ReadAllBytes(Resultados);
            Invocar(Modificar(ventana, todas[0]), "GuardarBtn_Click", null, null);

            var vista = Modificar(ventana, todas[0]);
            Control<TextBox>(vista, "comentarioTB").Text = "corregida";
            Contestar(() => Invocar(vista, "GuardarBtn_Click", null, null), "NoBtn_Click", "Exportada-modificar", m =>
                Assert.StartsWith("Se exportó el 21/12/2026 a las 18:05.", ((TextBlock)m.FindName("TextoText")).Text));
            Assert.Equal(antes, File.ReadAllBytes(Resultados));
            Contestar(() => Invocar(vista, "GuardarBtn_Click", null, null), "SiBtn_Click");

            todas = Gestion.Leer(Resultados, out _);
            Assert.Equal("corregida", todas[0].Comentario);
            Assert.Empty(Exportadas.SinExportar(Resultados, todas));

            vista = Modificar(ventana, todas[0]);
            Contestar(() => Invocar(vista, "SiEliminarBtn_Click", null, null), "NoBtn_Click");
            Assert.Equal(11, Gestion.Leer(Resultados, out _).Count);
            Contestar(() => Invocar(vista, "SiEliminarBtn_Click", null, null), "SiBtn_Click", "Exportada-eliminar");
            Assert.Equal(10, Gestion.Leer(Resultados, out _).Count);
            ventana.Close();
        });

        [Fact]
        public void Abrir_y_guardar_sin_cambios_deja_el_archivo_identico() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            EscribirGestiones(
                // Con segundos.
                Linea(1, "Academia Delta", "B00000001", "IVA trimestral", "22-12-2026 09:00:07", "22-12-2026 10:00:53", "00:50:28",
                    "  con espacios  ", "22-12-2026 09:10:11 - 22-12-2026 09:20:29"),
                // El tiempo contado no cuadra con la resta.
                Linea(2, "Bar Los Olivos", "B00000003", "Consulta", "22-12-2026 09:00:00", "22-12-2026 10:00:00", "00:12:34", ""),
                // La empresa y el tipo ya no están en el catálogo.
                Linea(3, "Empresa Borrada SA", "X99999999", "Tipo borrado", "22-12-2026 09:00:00", "22-12-2026 10:00:00", "01:00:00", "antigua"),
                // Siguen en el catálogo, pero con otro NIF y otras mayúsculas.
                Linea(4, "ACADEMIA DELTA", "Z11111111", "renta", "22-12-2026 09:00:00", "22-12-2026 10:00:00", "01:00:00", ""),
                // Tiempos incoherentes: fin antes del inicio, y pausas desordenadas y fuera.
                Linea(5, "Viveros del Sur", "B00000019", "Renta", "22-12-2026 10:00:00", "22-12-2026 09:00:00", "00:00:00", ""),
                Linea(6, "Viveros del Sur", "B00000019", "Renta", "22-12-2026 10:00:00", "22-12-2026 11:00:00", "00:30:00", "",
                    "22-12-2026 12:00:00 - 22-12-2026 12:10:00", "22-12-2026 10:05:00 - 22-12-2026 10:10:00"),
                // De un día para otro y de varios días.
                Linea(7, "Academia Delta", "B00000001", "Renta", "22-12-2026 23:30:00", "23-12-2026 00:20:00", "00:35:00", "",
                    "22-12-2026 23:50:00 - 23-12-2026 00:05:00"),
                Linea(8, "Academia Delta", "B00000001", "Renta", "20-12-2026 09:00:00", "23-12-2026 17:00:00", "80:00:00", ""));
            byte[] antes = File.ReadAllBytes(Resultados);

            var ventana = AbrirVentana(1296, 939);
            var gestiones = Gestion.Leer(Resultados, out _);
            Assert.Equal(8, gestiones.Count);
            foreach (var gestion in gestiones)
            {
                var vista = Modificar(ventana, gestion);
                Assert.Equal(gestion.Empresa.Nombre, Control<TextBlock>(vista, "EmpresaText").Text);
                Assert.Equal(gestion.Tipo.Nombre, Control<TextBlock>(vista, "TipoText").Text);
                Assert.True(Control<Button>(vista, "GuardarBtn").IsEnabled);
                File.Delete(Resultados + ".bak");
                Invocar(vista, "GuardarBtn_Click", null, null);
                Assert.True(File.Exists(Resultados + ".bak"), "No se ha guardado la gestión " + gestion.Id);
                Assert.Equal(antes, File.ReadAllBytes(Resultados));
            }

            // Buscar no cambia lo elegido, ni siquiera cuando ya no está en el catálogo.
            var otra = Modificar(ventana, gestiones[2]);
            var empresas = Control<ListaCatalogo>(otra, "EmpresasListBox");
            Assert.Null(empresas.SelectedItem);
            Control<TextBox>(otra, "empresaTB").Text = "olivos";
            Assert.Single(empresas.Items);
            Assert.Equal("Empresa Borrada SA", Control<TextBlock>(otra, "EmpresaText").Text);
            Capturar(ventana, "g_modificar_fuera_de_catalogo");

            // Al elegir otra, se guarda la del catálogo.
            empresas.SelectedIndex = 0;
            Assert.Equal("Bar Los Olivos", Control<TextBlock>(otra, "EmpresaText").Text);
            Invocar(otra, "GuardarBtn_Click", null, null);
            var guardada = Gestion.Leer(Resultados, out _)[2];
            Assert.Equal(("Bar Los Olivos", "B00000003", "Tipo borrado", "antigua"),
                (guardada.Empresa.Nombre, guardada.Empresa.NIF, guardada.Tipo.Nombre, guardada.Comentario));
            ventana.Close();
        });

        [Fact]
        public void Un_clic_abre_la_gestion() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar();
            var ventana = AbrirVentana(1296, 939);
            var (lista, filas) = AbrirGestiones(ventana, 11);
            var fila = (Button)filas.Children[3];
            var gestion = (Gestion)fila.Tag;

            foreach (var evento in new[] { Mouse.MouseDownEvent, Mouse.MouseUpEvent })
                fila.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = evento });
            Assert.Same(lista, Campo<UIElement>(ventana, "_vistaActual"));

            fila.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Vaciar();
            var vista = Campo<ModificarGestionView>(ventana, "_vistaActual");
            Assert.Equal(gestion.Comentario, Control<TextBox>(vista, "comentarioTB").Text);

            // El segundo clic de un doble clic no pulsa nada; después todo funciona como siempre.
            var cancelar = Control<Button>(vista, "CancelarBtn");
            bool Pulsar(int veces)
            {
                var clic = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent };
                typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(clic, veces);
                cancelar.RaiseEvent(clic);
                return clic.Handled;
            }
            Assert.True(Pulsar(2));
            Assert.False(Pulsar(1));
            Assert.False(Pulsar(2));
            ventana.Close();
        });

        [Fact]
        public void Eliminar_pide_confirmacion() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar();
            string[] antes = File.ReadAllLines(Resultados);
            var ventana = AbrirVentana(1296, 939);
            var (lista, filas) = AbrirGestiones(ventana, 11);
            var gestion = (Gestion)((Button)filas.Children[0]).Tag;

            var vista = Modificar(ventana, gestion);
            var eliminar = Control<Button>(vista, "EliminarBtn");
            var pregunta = Control<PanelFlexible>(vista, "ConfirmacionPanel");
            Assert.Equal((true, false), (eliminar.IsVisible, pregunta.IsVisible));

            Point sitio = eliminar.TranslatePoint(default, vista);
            Invocar(vista, "EliminarBtn_Click", null, null);
            Assert.Equal((false, true), (eliminar.IsVisible, pregunta.IsVisible));
            Vaciar();
            var no = Control<Button>(vista, "NoEliminarBtn");
            Assert.True(no.TranslatePoint(new Point(no.ActualWidth, 0), vista).X <= vista.ActualWidth, "La pregunta se sale de la pantalla");
            Assert.Null(LayoutInformation.GetLayoutClip(pregunta));
            Capturar(ventana, "g_modificar_eliminar");

            // Un doble clic en Eliminar cae en "No", nunca en "Sí".
            Assert.Equal((sitio, eliminar.ActualWidth), (no.TranslatePoint(default, vista), no.ActualWidth));
            Invocar(vista, "NoEliminarBtn_Click", null, null);
            Assert.Equal((true, false), (eliminar.IsVisible, pregunta.IsVisible));
            Assert.Equal(antes, File.ReadAllLines(Resultados));

            Invocar(vista, "EliminarBtn_Click", null, null);
            Invocar(vista, "SiEliminarBtn_Click", null, null);
            Assert.Same(lista, Campo<UIElement>(ventana, "_vistaActual"));
            Assert.Equal(antes.Where(l => l.Split('\t')[1] != gestion.Id), File.ReadAllLines(Resultados));
            Esperar(() => filas.Children.Count == 10);
            ventana.Close();
        });

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Modificar_respeta_las_filas_elegidas_en_Configuracion(bool tresFilas) => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar(c => c.inicio_en_tres_filas = tresFilas);
            var ventana = AbrirVentana(1296, 939);
            var gestion = Gestion.Leer(Resultados, out _).Single(g => g.Comentario == "Falta la factura de noviembre");
            var vista = Modificar(ventana, gestion);
            var empresas = Control<ListaCatalogo>(vista, "EmpresasListBox");
            var tipos = Control<ListaCatalogo>(vista, "TiposListBox");
            var datos = Control<Border>(vista, "DatosBorder");
            var elegidos = Control<StackPanel>(vista, "ElegidosPanel");
            string n = "g_modificar_" + (tresFilas ? 3 : 2) + "filas";
            Point Sitio(UIElement e) => e.TranslatePoint(default, vista);

            double finDeListas = Sitio(empresas).Y + empresas.ActualHeight;
            Assert.Equal(tresFilas, Sitio(datos).Y > finDeListas);
            Assert.Equal(tresFilas, !elegidos.IsVisible);
            if (tresFilas)
            {
                // Alineados con las columnas de arriba.
                Assert.Equal(Sitio(Control<TextBox>(vista, "tipoTB")).X, Sitio(Control<CheckBox>(vista, "CobrarCB")).X, 1.0);
            }
            Capturar(ventana, n);

            // Los botones, en orden y siempre a la vista.
            var botones = new[] { "GuardarBtn", "CancelarBtn", "EliminarBtn" }.Select(b => Control<Button>(vista, b)).ToArray();
            Assert.Equal(botones, botones.OrderBy(b => Sitio(b).X));
            Assert.Same(ventana.FindResource("DangerBrush"), botones[2].BorderBrush);
            var pagina = Control<ScrollViewer>(vista, "PageScrollViewer");
            foreach (var (ancho, alto) in new[] { (1296, 1400), (1296, 939), (1296, 800), (700, 939), (420, 700) })
            {
                (ventana.Width, ventana.Height) = (ancho, alto);
                Vaciar();
                Capturar(ventana, $"{n}_{ancho}x{alto}");
                pagina.ScrollToEnd();
                Vaciar();
                Assert.All(botones, b => Assert.InRange(Sitio(b).X + b.ActualWidth, 0, vista.ActualWidth));
                Assert.All(botones, b => Assert.InRange(Sitio(b).Y, 0, vista.ActualHeight));

                Rect Zona(string b)
                {
                    var boton = Control<Button>(vista, b);
                    return new Rect(Sitio(boton), boton.RenderSize);
                }
                Rect eliminar = Zona("EliminarBtn");
                Invocar(vista, "EliminarBtn_Click", null, null);
                Vaciar();
                Assert.False(eliminar.IntersectsWith(Zona("SiEliminarBtn")), $"\"Sí\" queda sobre Eliminar con {ancho} de ancho");
                Assert.InRange(Zona("SiEliminarBtn").Right, 0, vista.ActualWidth);
                Assert.InRange(Zona("NoEliminarBtn").Right, 0, vista.ActualWidth);
                Invocar(vista, "NoEliminarBtn_Click", null, null);
                Vaciar();

                Assert.Equal(0, empresas.ActualHeight % 40);
                Assert.Equal(empresas.ActualHeight, tipos.ActualHeight);
                foreach (var lista in new[] { empresas, tipos })
                {
                    var fila = (ListBoxItem)lista.ItemContainerGenerator.ContainerFromItem(lista.SelectedItem);
                    Assert.InRange(fila.TranslatePoint(default, lista).Y, -0.5, lista.ActualHeight - fila.ActualHeight + 0.5);
                }
                pagina.ScrollToTop();
                if (alto == 1400)
                {
                    Assert.Equal(0, pagina.ScrollableHeight);
                    Assert.True(empresas.ActualHeight > 320);
                }
            }

            // Con el tabulador, los botones van después de los datos.
            vista.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            Assert.Same(Control<TextBox>(vista, "empresaTB"), FocusManager.GetFocusedElement(ventana));
            vista.MoveFocus(new TraversalRequest(FocusNavigationDirection.Last));
            Assert.Same(botones[2], FocusManager.GetFocusedElement(ventana));

            // Si la empresa ya no está en el catálogo no hay nada marcado en la lista: se dice cuál es.
            (ventana.Width, ventana.Height) = (1296, 939);
            gestion.Empresa = new Empresa { Nombre = "Empresa Borrada SA", NIF = "X99999999" };
            vista = Modificar(ventana, gestion);
            Assert.True(Control<StackPanel>(vista, "ElegidosPanel").IsVisible);
            Capturar(ventana, n + "_fuera_de_catalogo");
            ventana.Close();
        });

        [Fact]
        public void Gestion_que_pasa_de_medianoche() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            EscribirGestiones(Linea(1, "Academia Delta", "B00000001", "Renta", "22-12-2026 23:30:00", "23-12-2026 00:20:00", "00:35:00", "",
                "22-12-2026 23:50:00 - 23-12-2026 00:05:00"));

            var ventana = AbrirVentana(1296, 939);
            var vista = Modificar(ventana, Gestion.Leer(Resultados, out _)[0]);
            var regla = Control<ReglaTiempos>(vista, "Regla");
            var campos = Campo<List<CampoHora>>(regla, "_campos");
            Assert.Equal(new[] { "23:30", "23:50", "0:05", "0:20" }, campos.Select(c => c.Text));
            Assert.Equal("0:35:00", regla.Total);
            Capturar(ventana, "g_modificar_medianoche");

            campos[3].Text = "0:30";
            Assert.Equal("0:45:00", regla.Total);
            Invocar(vista, "GuardarBtn_Click", null, null);
            var guardada = Gestion.Leer(Resultados, out _)[0];
            Assert.Equal((new DateTime(2026, 12, 22, 23, 30, 0), new DateTime(2026, 12, 23, 0, 30, 0), "00:45:00"),
                (guardada.FechaInicio, guardada.FechaFin, guardada.TiempoTotal));
            Assert.Equal(new DateTime(2026, 12, 23, 0, 5, 0), Assert.Single(guardada.Pausas).FechaFin);
            ventana.Close();
        });

        [Fact]
        public void Las_columnas_quedan_alineadas() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            const string largo = "Comunidad de Propietarios del Edificio Residencial Los Jardines de la Alameda Sociedad Limitada";
            EscribirGestiones(Enumerable.Range(1, 40).Select(i => Linea(i, i == 1 ? largo : "Academia Delta", "B00000001", "Renta",
                "22-12-2026 09:00:00", "22-12-2026 10:00:00", "100:00:00", i == 1 ? largo : "")).ToArray());

            var ventana = AbrirVentana(1296, 939);
            var (lista, filas) = AbrirGestiones(ventana, 40);
            var cabecera = Control<Grid>(lista, "cabeceraGrid");
            var desplazamiento = Control<ScrollViewer>(lista, "FilasScrollViewer");
            var filtros = Control<Border>(lista, "FiltrosPanel");
            double X(FrameworkElement elemento, double x = 0) => elemento.TranslatePoint(new Point(x, 0), lista).X;

            void Comprobar()
            {
                Vaciar();
                var celdas = (Grid)((Button)filas.Children[0]).Content;
                Assert.Equal(cabecera.ActualWidth, celdas.ActualWidth, 0.5);
                for (int i = 0; i < cabecera.ColumnDefinitions.Count; i++)
                    Assert.Equal(X(cabecera, cabecera.ColumnDefinitions[i].Offset), X(celdas, celdas.ColumnDefinitions[i].Offset), 0.5);
            }

            Comprobar();
            Assert.True(desplazamiento.ScrollableHeight > 0);
            Assert.Equal(0, desplazamiento.ScrollableWidth);
            Assert.Equal(X(filtros, filtros.ActualWidth), X(cabecera, cabecera.ActualWidth), 0.5);

            // El texto completo solo sale cuando no cabe.
            var recortada = (TextBlock)((Grid)((Button)filas.Children[0]).Content).Children[0];
            var entera = (TextBlock)((Grid)((Button)filas.Children[1]).Content).Children[0];
            Assert.Equal((largo, "Academia Delta"), (recortada.ToolTip, entera.ToolTip));
            Assert.Equal((false, true), (SinGlobo(recortada), SinGlobo(entera)));
            Capturar(ventana, "g_nombres_largos");

            ventana.Width = 700;
            Comprobar();
            Assert.Equal(1080, cabecera.ActualWidth, 0.5);
            Capturar(ventana, "g_estrecha");

            // Con el ancho mínimo, el indicador de orden cabe en todas las columnas que ordenan.
            foreach (var titulo in cabecera.Children.OfType<Label>().Where(t => t.Tag != null))
            {
                Invocar(lista, "OrdenarColumna_MouseDown", titulo, null);
                Vaciar();
                var texto = new TextBlock { Text = (string)titulo.Content, FontSize = titulo.FontSize, FontWeight = titulo.FontWeight, FontFamily = titulo.FontFamily };
                texto.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double hueco = titulo.ActualWidth - titulo.Padding.Left - titulo.Padding.Right;
                Assert.True(texto.DesiredSize.Width <= hueco, $"\"{titulo.Content}\" no cabe: {texto.DesiredSize.Width} en {hueco}");
            }
            Capturar(ventana, "g_estrecha_ordenada");
            desplazamiento.ScrollToRightEnd();
            Comprobar();
            Assert.True(desplazamiento.HorizontalOffset > 0);
            Capturar(ventana, "g_estrecha_derecha");

            // Ventana baja: la tabla conserva un mínimo y la página tiene barra.
            ventana.Height = 450;
            Vaciar();
            Assert.True(Control<ScrollViewer>(lista, "PaginaScrollViewer").ScrollableHeight > 0);
            Assert.True(desplazamiento.ActualHeight >= 200);
            Capturar(ventana, "g_baja");

            (ventana.Width, ventana.Height) = (1296, 939);
            desplazamiento.ScrollToLeftEnd();
            Comprobar();
            Assert.Equal(X(filtros, filtros.ActualWidth), X(cabecera, cabecera.ActualWidth), 0.5);

            var otra = Modificar(ventana, (Gestion)((Button)filas.Children[0]).Tag);
            Capturar(ventana, "g_modificar_nombres_largos");
            ventana.Width = 700;
            Vaciar();
            Assert.Equal(280, Control<ListBox>(otra, "EmpresasListBox").ActualHeight);
            Capturar(ventana, "g_modificar_estrecha");
            ventana.Close();
        });

        [Fact]
        public void El_tamaño_de_pagina_se_elige_o_se_escribe() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar();
            var ventana = AbrirVentana(1296, 939);
            var (lista, filas) = AbrirGestiones(ventana, 11);
            var tamaño = Control<ComboBox>(lista, "TamañoPaginaComboBox");
            var pagina = Control<TextBlock>(lista, "PaginaTextBlock");
            var escrito = (TextBox)tamaño.Template.FindName("PART_EditableTextBox", tamaño);
            Assert.True(escrito.IsVisible);
            Assert.Equal("100", escrito.Text);

            escrito.Text = "4";
            escrito.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(escrito)!, 0, Key.Enter)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent
            });
            Assert.Equal((4, "Página 1 de 3", 4), (filas.Children.Count, pagina.Text, Global.GlobalConfiguration.gestiones_por_pagina));

            escrito.Text = "6";
            tamaño.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Assert.Equal((6, "Página 1 de 2"), (filas.Children.Count, pagina.Text));
            Assert.Contains("\"gestiones_por_pagina\": 6", File.ReadAllText(Archivos.RutaConfiguracion));

            escrito.Text = "nada";
            tamaño.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Assert.Equal("6", escrito.Text);

            tamaño.SelectedIndex = 0;
            Vaciar();
            Assert.Equal((11, "25", 25), (filas.Children.Count, escrito.Text, Global.GlobalConfiguration.gestiones_por_pagina));
            ventana.Close();
        });

        [Fact]
        public void Con_los_datos_del_diseño() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            Configurar();
            var ventana = AbrirVentana(1296, 939);
            var (lista, filas) = AbrirGestiones(ventana, 11);
            Control<DatePicker>(lista, "FiltroDesdeDP").SelectedDate = new DateTime(2026, 12, 1);
            Control<DatePicker>(lista, "FiltroHastaDP").SelectedDate = new DateTime(2026, 12, 31);
            Capturar(ventana, "FinalGestiones");

            var gestion = filas.Children.OfType<Button>().Select(f => (Gestion)f.Tag)
                .Single(g => g.Empresa.Nombre == "Construcciones Peñalver" && g.Tipo.Nombre == "IVA trimestral");
            Modificar(ventana, gestion);
            Capturar(ventana, "FinalModificar");

            DateTime H(int hora, int minuto) => Hoy.AddHours(hora).AddMinutes(minuto);
            var cinco = gestion.CopiarParaEditar();
            cinco.CambiarTiempos(H(9, 30), H(11, 5), new[] { (9, 45, 50), (10, 5, 12), (10, 25, 32), (10, 45, 48), (10, 55, 58) }
                .Select(p => new Pausa { FechaInicio = H(p.Item1, p.Item2), FechaFin = H(p.Item1, p.Item3) }).ToList());
            var vista = Modificar(ventana, cinco);
            Capturar(ventana, "FinalModificar-cinco-pausas");
            Control<ScrollViewer>(vista, "PageScrollViewer").ScrollToEnd();
            Capturar(ventana, "FinalModificar-cinco-pausas-abajo");

            ventana.MostrarModificarGestion(null);
            Vaciar();
            Capturar(ventana, "g_añadir");
            ventana.Close();
        });

        [Fact]
        public void Sin_gestiones() => EnHiloDeInterfaz(() =>
        {
            CrearDatosDelDiseño(Hoy);
            EscribirGestiones();
            var ventana = AbrirVentana(1296, 939);
            var (lista, _) = AbrirGestiones(ventana, 0);
            Esperar(() => Control<TextBlock>(lista, "PaginaTextBlock").Text == "Página 1 de 1");
            Capturar(ventana, "g_sin_gestiones");
            ventana.Close();
        });

        // ------------------------------------------------------------
        //  Utilidades
        // ------------------------------------------------------------

        private static string Linea(int id, string empresa, string nif, string tipo, string inicio, string fin, string tiempo,
            string comentario, params string[] pausas) =>
            string.Join('\t', new[] { "prueba", id.ToString(), empresa, nif, tipo, "SI", inicio, fin, tiempo, comentario }.Concat(pausas));

        /// <summary>Sustituye las gestiones, con la misma codificación con la que escribe la aplicación.</summary>
        private void EscribirGestiones(params string[] lineas)
        {
            File.WriteAllLines(Resultados, lineas.Prepend(Gestion.Cabecera), new UTF8Encoding(true));
            Configurar();
        }

        private static (Lista, StackPanel) AbrirGestiones(MainWindow ventana, int filasEsperadas)
        {
            ventana.VolverAGestiones();
            var lista = Campo<Lista>(ventana, "gestionUserControl");
            var filas = Control<StackPanel>(lista, "GestionesStackPanel");
            Esperar(() => filas.Children.Count == filasEsperadas);
            Vaciar();
            return (lista, filas);
        }

        private static ModificarGestionView Modificar(MainWindow ventana, Gestion gestion)
        {
            ventana.MostrarModificarGestion(gestion);
            Vaciar();
            return Campo<ModificarGestionView>(ventana, "_vistaActual");
        }

        private static T Control<T>(FrameworkElement vista, string nombre) where T : class =>
            Assert.IsAssignableFrom<T>(vista.FindName(nombre));

        /// <summary>Si al pasar el ratón por la celda no sale el globo.</summary>
        private static bool SinGlobo(TextBlock celda)
        {
            var abrir = (ToolTipEventArgs)Activator.CreateInstance(typeof(ToolTipEventArgs),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { true }, null)!;
            abrir.RoutedEvent = ToolTipService.ToolTipOpeningEvent;
            celda.RaiseEvent(abrir);
            return abrir.Handled;
        }
    }
}
