using ContadorAsesoria.Model;
using ContadorAsesoria.Views.Gestiones;
using ContadorAsesoria.Windows;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>
    /// Recorre el flujo "Gestiones → Modificar → Guardar" con la ventana real (fuera de la pantalla) y
    /// un volumen de datos grande, y después la recuperación de una gestión a medias. Con la variable CAPTURAS guarda además imágenes de cada pantalla.
    /// </summary>
    [Collection("Gestión en curso")]
    public sealed class ModificarGestionUiTests
    {
        private const int Empresas = 400;
        private const int Gestiones = 5000;

        private readonly ITestOutputHelper _salida;
        public ModificarGestionUiTests(ITestOutputHelper salida) => _salida = salida;

        [Fact]
        public void Modificar_y_guardar_con_muchos_datos()
        {
            string carpeta = Directory.CreateTempSubdirectory("contador").FullName;
            string enCursoAnterior = GestionPendiente.Carpeta;
            GestionPendiente.Carpeta = Path.Combine(carpeta, "en_curso");
            try
            {
                EnHiloDeInterfaz(() => Recorrer(carpeta));
            }
            finally
            {
                GestionPendiente.Carpeta = enCursoAnterior;
                File.Delete(Archivos.RutaConfiguracion);
                Directory.Delete(carpeta, recursive: true);
            }
        }

        private void Recorrer(string carpeta)
        {
            string resultados = Path.Combine(carpeta, "resultados.txt");
            CrearDatos(carpeta, resultados);
            string[] antes = File.ReadAllLines(resultados);

            // Una Application normal con el tema: la clase App abriría su propia ventana al arrancar.
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ContadorAsesoria;component/Themes/Theme.xaml", UriKind.Relative)
            });
            var ventana = new MainWindow { Left = -20000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
            Assert.False(ventana.ArranqueCancelado);
            ventana.Show();
            ventana.Width = 1280;
            ventana.Height = 800;
            Esperar(() => ventana.IsLoaded);
            Capturar(ventana, "1_inicio");

            ventana.VolverAGestiones();
            var lista = Campo<Views.Gestiones.Gestiones>(ventana, "gestionUserControl");
            var filas = (StackPanel)lista.FindName("GestionesStackPanel");
            Esperar(() => filas.Children.Count == 100);
            Capturar(ventana, "2_gestiones");

            // Se ordena por empresa y se pasa a la página 2: antes esto desordenaba el archivo al guardar.
            var cabecera = ((Grid)lista.FindName("cabeceraGrid")).Children.OfType<Label>().First();
            Invocar(lista, "OrdenarColumna_MouseDown", cabecera, null);
            Invocar(lista, "PaginaSiguiente_Click", null, null);
            var pagina = (TextBlock)lista.FindName("PaginaTextBlock");
            Assert.StartsWith("Página 2 ", pagina.Text);

            var gestion = Campo<List<Gestion>>(lista, "gestiones")[105];
            var vista = Medir("abrir modificar", 500, () =>
            {
                ventana.MostrarModificarGestion(gestion);
                Vaciar();
                return Campo<ModificarGestionView>(ventana, "_vistaActual");
            });
            Capturar(ventana, "3_modificar");

            var guardar = (Button)vista.FindName("GuardarBtn");
            var empresa = (TextBox)vista.FindName("empresaTB");
            var empresas = (ListBox)vista.FindName("EmpresasListBox");
            Assert.True(guardar.IsEnabled);
            Assert.Single(empresas.Items);

            Medir("vaciar filtro de empresa", 300, () => { empresa.Text = ""; Vaciar(); return 0; });
            Assert.Equal(Empresas, empresas.Items.Count);
            Assert.False(guardar.IsEnabled);
            empresas.SelectedIndex = 2;
            Assert.True(guardar.IsEnabled);
            Capturar(ventana, "4_modificar_lista");

            ((TextBox)vista.FindName("comentarioTB")).Text = "EDITADA";
            Medir("guardar y volver a la lista", 1500, () =>
            {
                Invocar(vista, "GuardarBtn_Click", null, null);
                Esperar(() => Campo<List<Gestion>>(lista, "gestiones").Any(g => g.Comentario == "EDITADA"));
                Vaciar();
                return 0;
            });

            string[] despues = File.ReadAllLines(resultados);
            var distintas = Enumerable.Range(0, antes.Length).Where(i => antes[i] != despues[i]).ToList();
            Assert.Equal(antes.Length, despues.Length);
            Assert.Equal(gestion.Id, despues[Assert.Single(distintas)].Split('\t')[1]);
            Assert.StartsWith("Página 2 ", pagina.Text);
            Assert.EndsWith("▼", (string)cabecera.Content);

            ModificarPausas(ventana, lista, resultados);
            AñadirAMano(ventana, lista, resultados);
            File.WriteAllLines(resultados, despues, new UTF8Encoding(true));
            Esperar(() => Recargada(ventana, lista).Count == Gestiones);

            Filtrar(ventana, lista);

            Invocar(ventana, "ConfiguracionMenuItem_Click", null, null);
            Capturar(ventana, "5_configuracion");
            RutaNoValida(ventana, carpeta);
            MinutosDeInactividad(ventana);

            BotonesDeDatos(ventana);

            RecuperarYContinuar(ventana, resultados);
            RecuperarYGuardar(ventana, resultados);
            ApagarYGuardar(ventana, resultados);
            VolverDeUnaAusencia(ventana, resultados);
            Assert.Equal(antes.Length + 4, File.ReadAllLines(resultados).Length);
            Assert.Empty(Directory.GetFileSystemEntries(GestionPendiente.Carpeta));

            ventana.Close();
        }

        /// <summary>Empresas y Tipos tienen los mismos botones, con el mismo aspecto y la misma lógica.</summary>
        private static void BotonesDeDatos(MainWindow ventana)
        {
            Invocar(ventana, "DatosMenuItem_Click", null, null);
            Vaciar();
            var datos = Campo<Views.Datos.DatosView>(ventana, "_vistaActual");
            T Control<T>(string nombre) where T : class => Assert.IsAssignableFrom<T>(datos.FindName(nombre));
            var pestañas = ((Grid)((Grid)datos.Content).Children[0]).Children.OfType<TabControl>().Single();

            foreach (var boton in new[] { "GuardarBtn", "AnadirBtn", "EliminarBtn" })
            {
                var (empresa, tipo) = (Control<Button>("empresa" + boton), Control<Button>("tipo" + boton));
                Assert.Same(empresa.Style, tipo.Style);
                Assert.Equal((empresa.Content, empresa.Width, empresa.Margin), (tipo.Content, tipo.Width, tipo.Margin));
            }

            var casos = new[] { (Prefijo: "empresa", Lista: "EmpresasStackPanel", Clic: "EmpresaItem_MouseDown"), (Prefijo: "tipo", Lista: "TiposStackPanel", Clic: "TipoItem_MouseDown") };
            for (int i = 0; i < casos.Length; i++)
            {
                var caso = casos[i];
                pestañas.SelectedIndex = i;
                Vaciar();

                (bool Guardar, bool Añadir, bool Eliminar) Activos() => (Control<Button>(caso.Prefijo + "GuardarBtn").IsEnabled,
                    Control<Button>(caso.Prefijo + "AnadirBtn").IsEnabled, Control<Button>(caso.Prefijo + "EliminarBtn").IsEnabled);
                var nombre = Control<TextBox>(caso.Prefijo + "NombreTB");
                var item = Control<StackPanel>(caso.Lista).Children[0];

                Assert.Equal((false, false, false), Activos());
                Capturar(ventana, $"10_datos_{caso.Prefijo}");
                Control<TextBox>(caso.Prefijo + "AbrevTB").Text = "NUEVA";
                nombre.Text = "Nombre nuevo";
                if (i == 0)
                    Control<TextBox>("empresaNifTB").Text = "B99999999";
                Assert.Equal((false, true, false), Activos());
                Invocar(datos, caso.Clic, item, null);
                Assert.Equal((false, false, true), Activos());
                nombre.Text += " cambiado";
                Assert.Equal((true, false, true), Activos());
                Invocar(datos, caso.Clic, item, null);
                Assert.Equal((false, false, false), Activos());
            }
        }

        private static List<Gestion> Recargada(MainWindow ventana, Views.Gestiones.Gestiones lista)
        {
            ventana.VolverAGestiones();
            Invocar(lista, "GridGestionesLoaded", null, null);
            Vaciar();
            return Campo<List<Gestion>>(lista, "todas");
        }

        private static void PonerHoras(FilaPausa fila, string inicio, string fin)
        {
            ((TextBox)fila.InicioFH.FindName("HoraTB")).Text = inicio;
            ((TextBox)fila.FinFH.FindName("HoraTB")).Text = fin;
        }

        /// <summary>Una gestión de 40 minutos con una pausa de 10: se cambia, se añade otra y se quita la primera.</summary>
        private void ModificarPausas(MainWindow ventana, Views.Gestiones.Gestiones lista, string resultados)
        {
            var gestion = Campo<List<Gestion>>(lista, "todas").First(g => g.Pausas.Count == 1);
            ventana.MostrarModificarGestion(gestion);
            Vaciar();
            var vista = Campo<ModificarGestionView>(ventana, "_vistaActual");
            var tiempo = (TextBlock)vista.FindName("TiempoText");
            var panel = (StackPanel)vista.FindName("PausasPanel");
            Assert.Equal("00:30:00", tiempo.Text);

            var primera = Assert.Single(panel.Children.OfType<FilaPausa>());
            Assert.Equal(gestion.Pausas[0].FechaInicio, primera.InicioFH.Valor);
            primera.FinFH.Valor = primera.InicioFH.Valor!.Value.AddMinutes(5);
            Assert.Equal("00:35:00", tiempo.Text);

            Invocar(vista, "AñadirPausa_Click", null, null);
            Assert.Equal("–", tiempo.Text);
            var segunda = (FilaPausa)panel.Children[1];
            Assert.Equal(gestion.FechaInicio.Date, segunda.InicioFH.Fecha);
            string hora = gestion.FechaInicio.ToString("HH");
            PonerHoras(segunda, hora + ":30", hora + ":50");  // termina después que la gestión
            Assert.Equal("–", tiempo.Text);
            string[] antes = File.ReadAllLines(resultados);
            _mensajeEsperado = $"La pausa de {hora}:30:00 a {hora}:50:00 queda fuera";
            Invocar(vista, "GuardarBtn_Click", null, null);
            Assert.Equal(antes, File.ReadAllLines(resultados));

            PonerHoras(segunda, hora + ":30", hora + ":32:30");
            Assert.Equal("00:32:30", tiempo.Text);
            Capturar(ventana, "13_pausas");
            Invocar(primera, "QuitarBtn_Click", null, null);
            Assert.Equal("00:37:30", tiempo.Text);

            Invocar(vista, "GuardarBtn_Click", null, null);
            var guardada = Recargada(ventana, lista).Single(g => g.Id == gestion.Id);
            Assert.Equal("00:37:30", guardada.TiempoTotal);
            Assert.Equal(gestion.FechaInicio.AddMinutes(30), Assert.Single(guardada.Pausas).FechaInicio);
            Assert.Equal(antes.Length, File.ReadAllLines(resultados).Length);
        }

        private void AñadirAMano(MainWindow ventana, Views.Gestiones.Gestiones lista, string resultados)
        {
            Invocar(lista, "Añadir_Click", null, null);
            Vaciar();
            var vista = Campo<ModificarGestionView>(ventana, "_vistaActual");
            T Control<T>(string nombre) where T : class => Assert.IsAssignableFrom<T>(vista.FindName(nombre));
            var (inicio, fin) = (Control<FechaHora>("InicioFH"), Control<FechaHora>("FinFH"));
            Assert.Equal("Añadir gestión", Control<TextBlock>("TituloText").Text);
            Assert.False(Control<Button>("EliminarBtn").IsVisible);
            Assert.False(Control<Button>("GuardarBtn").IsEnabled);
            Assert.Equal((DateTime.Today, DateTime.Today), (inicio.Fecha, fin.Fecha));
            Capturar(ventana, "14_añadir");

            // En una ventana pequeña no se corta: sale la barra.
            (ventana.Width, ventana.Height) = (900, 600);
            Vaciar();
            Assert.True(Control<ScrollViewer>("PageScrollViewer").ScrollableHeight > 0);
            Capturar(ventana, "15_añadir_ventana_pequeña");
            (ventana.Width, ventana.Height) = (1280, 800);
            Vaciar();
            Assert.Equal(0, Control<ScrollViewer>("PageScrollViewer").ScrollableHeight);

            Control<ListBox>("EmpresasListBox").SelectedIndex = 4;
            Control<ListBox>("TiposListBox").SelectedIndex = 2;
            Control<TextBox>("comentarioTB").Text = "a mano";
            Assert.True(Control<Button>("GuardarBtn").IsEnabled);
            string[] antes = File.ReadAllLines(resultados);
            _mensajeEsperado = "Falta la fecha o la hora de inicio";
            Invocar(vista, "GuardarBtn_Click", null, null);
            Assert.Equal(antes, File.ReadAllLines(resultados));

            // La fecha de fin acompaña a la de inicio hasta que se cambia por su cuenta.
            var ayer = DateTime.Today.AddDays(-1);
            inicio.Fecha = ayer;
            Assert.Equal(ayer, fin.Fecha);
            ((TextBox)inicio.FindName("HoraTB")).Text = "9:05";
            ((TextBox)fin.FindName("HoraTB")).Text = "10:35:10";
            Assert.Equal("01:30:10", Control<TextBlock>("TiempoText").Text);
            Invocar(vista, "GuardarBtn_Click", null, null);

            Assert.True(Gestion.TryParse(File.ReadAllLines(resultados).Last(), out var guardada));
            Assert.Equal(antes, File.ReadAllLines(resultados).SkipLast(1));
            Assert.Equal(((Gestiones + 1).ToString(), "prueba", "Empresa Ejemplo 005 SL", "B00000005", "Tipo 03", "a mano", "01:30:10", false),
                (guardada.Id, guardada.Usuario, guardada.Empresa.Nombre, guardada.Empresa.NIF, guardada.Tipo.Nombre, guardada.Comentario, guardada.TiempoTotal, guardada.Cobrar));
            Assert.Equal((ayer.AddHours(9).AddMinutes(5), 0), (guardada.FechaInicio, guardada.Pausas.Count));
            Assert.Equal(Gestiones + 1, Recargada(ventana, lista).Count);
        }

        private void Filtrar(MainWindow ventana, Views.Gestiones.Gestiones lista)
        {
            List<Gestion> Visibles() => Campo<List<Gestion>>(lista, "gestiones");
            T Control<T>(string nombre) where T : class => Assert.IsAssignableFrom<T>(lista.FindName(nombre));
            var empresa = Control<TextBox>("FiltroEmpresaTB");
            var tipo = Control<ComboBox>("FiltroTipoCB");
            var periodo = Control<ComboBox>("FiltroPeriodoCB");
            var desde = Control<DatePicker>("FiltroDesdeDP");
            var hasta = Control<DatePicker>("FiltroHastaDP");
            var cobrar = Control<ComboBox>("FiltroCobrarCB");
            var limpiar = Control<Button>("LimpiarFiltrosBtn");
            var pagina = Control<TextBlock>("PaginaTextBlock");
            var vacio = Control<TextBlock>("SinResultadosText");
            var filas = Control<StackPanel>("GestionesStackPanel");
            void ElegirPeriodo(string nombre) =>
                periodo.SelectedItem = periodo.Items.OfType<ComboBoxItem>().Single(i => (string)i.Content == nombre);
            var todas = Visibles().ToList();
            Assert.Equal(Gestiones, todas.Count);
            Assert.False(limpiar.IsEnabled);
            Assert.Equal(26, tipo.Items.Count);

            empresa.Text = "EMPRESA ejemplo 10";
            Esperar(() => Visibles().Count < Gestiones);
            Assert.Equal(todas.Count(g => g.Empresa.Nombre.Contains("Ejemplo 10")), Visibles().Count);
            Assert.StartsWith("Página 1 ", pagina.Text);
            Assert.True(limpiar.IsEnabled);

            tipo.SelectedItem = "Tipo 05";
            cobrar.SelectedIndex = 1;
            desde.SelectedDate = new DateTime(2024, 1, 10);
            hasta.SelectedDate = new DateTime(2024, 6, 30);
            Assert.Equal("Otras fechas", ((ComboBoxItem)periodo.SelectedItem).Content);
            var esperadas = todas.Where(g => g.Empresa.Nombre.Contains("Ejemplo 10") && g.Tipo.Nombre == "Tipo 05" && g.Cobrar
                && g.FechaInicio >= new DateTime(2024, 1, 10) && g.FechaInicio < new DateTime(2024, 7, 1)).Select(g => g.Id);
            Assert.NotEmpty(Visibles());
            Assert.Equal(esperadas.OrderBy(id => id), Visibles().Select(g => g.Id).OrderBy(id => id));
            Assert.Equal(Visibles().Count, filas.Children.Count);
            Capturar(ventana, "8_filtros");

            // Los datos de prueba son de 2024: este mes no hay nada.
            ElegirPeriodo("Hoy");
            Assert.Equal((DateTime.Today, DateTime.Today), (desde.SelectedDate, hasta.SelectedDate));
            ElegirPeriodo("Esta semana");
            Assert.Equal(DayOfWeek.Monday, desde.SelectedDate!.Value.DayOfWeek);
            Assert.Equal(desde.SelectedDate.Value.AddDays(6), hasta.SelectedDate);
            Assert.InRange(DateTime.Today, desde.SelectedDate.Value, hasta.SelectedDate!.Value);
            ElegirPeriodo("Este mes");
            Assert.Equal(1, desde.SelectedDate!.Value.Day);
            Assert.Equal(1, hasta.SelectedDate!.Value.AddDays(1).Day);
            Assert.Equal("Este mes", ((ComboBoxItem)periodo.SelectedItem).Content);
            Assert.Empty(Visibles());
            Assert.Equal(Visibility.Visible, vacio.Visibility);
            Capturar(ventana, "9_filtros_sin_resultados");

            Medir("limpiar filtros", 1000, () => { Invocar(lista, "LimpiarFiltros_Click", null, null); Vaciar(); return 0; });
            Assert.Equal(Gestiones, Visibles().Count);
            Assert.Equal((0, 0, 0, ""), (tipo.SelectedIndex, periodo.SelectedIndex, cobrar.SelectedIndex, empresa.Text));
            Assert.Null(desde.SelectedDate);
            Assert.Null(hasta.SelectedDate);
            Assert.False(limpiar.IsEnabled);
            Assert.Equal(Visibility.Collapsed, vacio.Visibility);
        }

        private static void RecuperarYContinuar(MainWindow ventana, string resultados)
        {
            DejarAMedias("continuada");
            Responder(ventana, "Continuar_Click", "6_recuperar");

            var enCurso = Assert.Single(Application.Current.Windows.OfType<GestionEnCurso>());
            Esperar(() => enCurso.IsLoaded);
            Assert.False(ventana.IsVisible);
            Capturar(enCurso, "7_continuada");
            Assert.StartsWith("00:30:", Campo<TextBlock>(enCurso, "timerText").Text);

            Invocar(enCurso, "PauseButton_Click", null, null);
            Assert.EndsWith("EN PAUSA DESDE", File.ReadAllLines(
                Assert.Single(Directory.GetFiles(GestionPendiente.Carpeta, "*.txt")))[1].Split('\t')[0]);
            Invocar(enCurso, "ResumeButton_Click", null, null);
            Invocar(enCurso, "StopButton_Click", null, null);
            Assert.True(ventana.IsVisible);

            Assert.True(Gestion.TryParse(File.ReadAllLines(resultados).Last(), out var guardada));
            Assert.Equal("continuada", guardada.Comentario);
            Assert.StartsWith("00:30:", guardada.TiempoTotal);
            Assert.Equal(2, guardada.Pausas.Count);  // el tiempo con el programa cerrado y la de ahora
            Assert.InRange(guardada.FechaFin, DateTime.Now.AddMinutes(-1), DateTime.Now);
        }

        private static void RecuperarYGuardar(MainWindow ventana, string resultados)
        {
            DateTime ultimoRegistro = DejarAMedias("guardada");
            Responder(ventana, "Guardar_Click", null);

            Assert.Empty(Application.Current.Windows.OfType<GestionEnCurso>());
            Assert.True(Gestion.TryParse(File.ReadAllLines(resultados).Last(), out var guardada));
            Assert.Equal("guardada", guardada.Comentario);
            Assert.Equal("00:30:00", guardada.TiempoTotal);
            Assert.Equal(ultimoRegistro, guardada.FechaFin, TimeSpan.FromSeconds(1));
            Assert.Empty(guardada.Pausas);
        }

        /// <summary>Al apagar no se guarda en resultados: queda a medias, y se guarda una sola vez al volver.</summary>
        private static void ApagarYGuardar(MainWindow ventana, string resultados)
        {
            int antes = File.ReadAllLines(resultados).Length;
            DejarAMedias("apagada");
            Responder(ventana, "Continuar_Click", null);
            var enCurso = Assert.Single(Application.Current.Windows.OfType<GestionEnCurso>());
            Esperar(() => enCurso.IsLoaded);

            Invocar(enCurso, "Aplicacion_SessionEnding", null, null);
            enCurso.Close();
            Assert.Empty(Application.Current.Windows.OfType<GestionEnCurso>());
            Assert.Equal(antes, File.ReadAllLines(resultados).Length);

            ventana.Visibility = Visibility.Visible;
            Responder(ventana, "Guardar_Click", null);
            Assert.Equal(antes + 1, File.ReadAllLines(resultados).Length);
            Assert.True(Gestion.TryParse(File.ReadAllLines(resultados).Last(), out var guardada));
            Assert.Equal("apagada", guardada.Comentario);
            Assert.StartsWith("00:30:", guardada.TiempoTotal);
        }

        /// <summary>Las tres respuestas al volver tras una hora sin usar el equipo, con 30 minutos contados.</summary>
        private static void VolverDeUnaAusencia(MainWindow ventana, string resultados)
        {
            var contadorAnterior = Inactividad.Contador;
            uint contador = 1_000_000;
            Inactividad.Contador = () => (contador, contador);
            try
            {
                DejarAMedias("ausencias");
                Responder(ventana, "Continuar_Click", null);
                var enCurso = Assert.Single(Application.Current.Windows.OfType<GestionEnCurso>());
                Esperar(() => enCurso.IsLoaded);
                TextBlock Marcador() => Campo<TextBlock>(enCurso, "timerText");
                void Volver(string boton, string? captura, string metodo = "PreguntarAusencia", params object?[] args)
                {
                    contador += 3_600_000;
                    Responder<AvisoAusencia>(() => Invocar(enCurso, metodo, args), boton, captura);
                }

                Volver("Contar_Click", "11_ausencia");
                Esperar(() => Marcador().Text.StartsWith("01:30:"));

                // En la prueba el cronómetro no ha corrido durante la ausencia: descontarla no lo cambia.
                Volver("Descontar_Click", null);
                Assert.Equal(2, Campo<Gestion>(enCurso, "_gestionActual").Pausas.Count);
                Assert.StartsWith("01:30:", Marcador().Text);

                // En pausa no se pregunta.
                Invocar(enCurso, "PauseButton_Click", null, null);
                contador += 3_600_000;
                Invocar(enCurso, "PreguntarAusencia");
                Invocar(enCurso, "ResumeButton_Click", null, null);
                Invocar(enCurso, "PreguntarAusencia");

                DateTime ida = DateTime.Now;
                Volver("Finalizar_Click", null, "StopButton_Click", null, null);
                Assert.Empty(Application.Current.Windows.OfType<GestionEnCurso>());
                Assert.True(ventana.IsVisible);

                Assert.True(Gestion.TryParse(File.ReadAllLines(resultados).Last(), out var guardada));
                Assert.Equal("ausencias", guardada.Comentario);
                Assert.StartsWith("01:30:", guardada.TiempoTotal);
                Assert.Equal(3, guardada.Pausas.Count);
                Assert.Equal(ida, guardada.FechaFin, TimeSpan.FromSeconds(5));
            }
            finally
            {
                Inactividad.Contador = contadorAnterior;
            }
        }

        private void MinutosDeInactividad(MainWindow ventana)
        {
            var vista = Campo<Views.Configuracion.ConfiguracionUserControl>(ventana, "_vistaActual");
            var minutos = (TextBox)vista.FindName("inactividadTB");
            var guardar = (Button)vista.FindName("guardarBtn");
            Assert.Equal("15", minutos.Text);
            Assert.False(guardar.IsEnabled);

            minutos.Text = "-1";
            _mensajeEsperado = "Los minutos del aviso de inactividad";
            Invocar(vista, "SaveConfiguration");
            Assert.Equal(15, Global.GlobalConfiguration.minutos_inactividad);

            minutos.Text = "20";
            Assert.True(guardar.IsEnabled);
            Invocar(vista, "SaveConfiguration");
            Assert.False(guardar.IsEnabled);
            Assert.Equal(20, Global.GlobalConfiguration.minutos_inactividad);
            Assert.Contains("\"minutos_inactividad\":20", File.ReadAllText(Archivos.RutaConfiguracion));

            var pestañas = ((Grid)((Grid)vista.Content).Children[0]).Children.OfType<TabControl>().Single();
            pestañas.SelectedIndex = 1;
            Capturar(ventana, "12_configuracion_gestion");
        }

        /// <summary>Un archivo de empresas no vale como archivo de tipos: se avisa y no se guarda nada.</summary>
        private void RutaNoValida(MainWindow ventana, string carpeta)
        {
            var vista = Campo<Views.Configuracion.ConfiguracionUserControl>(ventana, "_vistaActual");
            var tipos = (TextBox)vista.FindName("tiposTB");
            string rutaAnterior = tipos.Text;
            string copia = Path.Combine(carpeta, "copia_empresas.txt");
            File.Copy(Path.Combine(carpeta, "empresas.txt"), copia);
            string configuracion = File.ReadAllText(Archivos.RutaConfiguracion);

            tipos.Text = copia;
            _mensajeEsperado = "La línea 1 del archivo de tipos";
            Invocar(vista, "SaveConfiguration");
            Assert.Equal(copia, tipos.Text);
            Assert.Equal(rutaAnterior, Global.GlobalConfiguration.ruta_archivo_tipos);
            Assert.Equal(configuracion, File.ReadAllText(Archivos.RutaConfiguracion));

            Invocar(vista, "restablecerBtn_Click", null, null);
            Assert.Equal(rutaAnterior, tipos.Text);
        }

        /// <summary>Lo que queda en disco si el programa se corta con 30 minutos contados.</summary>
        private static DateTime DejarAMedias(string comentario)
        {
            DateTime inicio = DateTime.Now.AddMinutes(-50);
            using var pendiente = GestionPendiente.Crear(new Gestion
            {
                Usuario = "prueba",
                Empresa = new Empresa { Nombre = "Empresa Ejemplo 001 SL", NIF = "B00000001" },
                Tipo = new Tipo { Nombre = "Tipo 01" },
                Comentario = comentario,
                FechaInicio = inicio
            });
            pendiente.Registrar(TimeSpan.FromMinutes(30), null, inicio.AddMinutes(30));
            return inicio.AddMinutes(30);
        }

        /// <summary>Abre la pregunta de recuperación y pulsa un botón cuando ya está en pantalla.</summary>
        private static void Responder(MainWindow ventana, string boton, string? captura) =>
            Responder<RecuperarGestion>(ventana.RecuperarGestiones, boton, captura);

        /// <summary>Hace algo que abre una pregunta y pulsa un botón cuando ya está en pantalla.</summary>
        private static void Responder<T>(Action abrir, string boton, string? captura) where T : Window
        {
            Exception? error = null;
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                var pregunta = Application.Current.Windows.OfType<T>().Single();
                try
                {
                    if (captura != null)
                        Capturar(pregunta, captura);
                    Invocar(pregunta, boton, null, null);
                }
                catch (Exception ex)
                {
                    error = ex;
                    pregunta.Close();
                }
            }));
            abrir();
            Assert.Null(error);
        }

        private static void CrearDatos(string carpeta, string resultados)
        {
            string empresas = Path.Combine(carpeta, "empresas.txt");
            string tipos = Path.Combine(carpeta, "tipos.txt");
            File.WriteAllLines(empresas, Enumerable.Range(1, Empresas).Select(i => $"E{i:000}\tEmpresa Ejemplo {i:000} SL\tB{i:00000000}"));
            File.WriteAllLines(tipos, Enumerable.Range(1, 25).Select(i => $"T{i:00}\tTipo {i:00}"));

            var origen = new DateTime(2024, 1, 8, 9, 0, 0);
            const string f = "dd-MM-yyyy HH:mm:ss";
            File.WriteAllLines(resultados, new[] { Gestion.Cabecera }.Concat(Enumerable.Range(1, Gestiones).Select(i =>
            {
                DateTime t = origen.AddHours(i);
                int e = i * 7 % Empresas + 1;
                bool pausa = i % 4 == 0;
                return $"prueba\t{i}\tEmpresa Ejemplo {e:000} SL\tB{e:00000000}\tTipo {i % 25 + 1:00}\t{(i % 3 == 0 ? "SI" : "NO")}" +
                       $"\t{t.ToString(f)}\t{t.AddMinutes(40).ToString(f)}\t{(pausa ? "00:30:00" : "00:40:00")}\tcomentario {i}" +
                       (pausa ? $"\t{t.AddMinutes(10).ToString(f)} - {t.AddMinutes(20).ToString(f)}" : "");
            })), new UTF8Encoding(true));

            File.WriteAllText(Archivos.RutaConfiguracion, Newtonsoft.Json.JsonConvert.SerializeObject(new Configuration.Configuration
            {
                usuario = "prueba",
                ruta_archivo_resultados = resultados,
                ruta_archivo_empresas = empresas,
                ruta_archivo_tipos = tipos
            }));
        }

        // ------------------------------------------------------------

        private T Medir<T>(string nombre, int maximoMs, Func<T> accion)
        {
            var reloj = Stopwatch.StartNew();
            T resultado = accion();
            _salida.WriteLine($"{nombre}: {reloj.ElapsedMilliseconds} ms");
            Assert.True(reloj.ElapsedMilliseconds < maximoMs, $"{nombre}: {reloj.ElapsedMilliseconds} ms (máximo {maximoMs})");
            return resultado;
        }

        private static T Campo<T>(object objeto, string nombre) where T : class =>
            Assert.IsAssignableFrom<T>(objeto.GetType().GetField(nombre, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(objeto));

        private static void Invocar(object objeto, string metodo, params object?[] args) =>
            objeto.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(objeto, args);

        /// <summary>Procesa todo lo pendiente en el hilo de interfaz (enlaces, medida, dibujo).</summary>
        private static void Vaciar() =>
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        private static void Esperar(Func<bool> condicion)
        {
            var reloj = Stopwatch.StartNew();
            while (!condicion())
            {
                Assert.True(reloj.ElapsedMilliseconds < 15_000, "La interfaz no ha llegado al estado esperado.");
                Vaciar();
                Thread.Sleep(1);
            }
        }

        private static void Capturar(Window ventana, string nombre)
        {
            string? carpeta = Environment.GetEnvironmentVariable("CAPTURAS");
            if (string.IsNullOrEmpty(carpeta))
                return;

            Vaciar();
            var contenido = (FrameworkElement)ventana.Content;
            var imagen = new RenderTargetBitmap((int)contenido.ActualWidth, (int)contenido.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            imagen.Render(contenido);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(imagen));
            Directory.CreateDirectory(carpeta);
            using var archivo = File.Create(Path.Combine(carpeta, nombre + ".png"));
            png.Save(archivo);
        }

        private static string? CerrarMensaje()
        {
            IntPtr dialogo = FindWindow("#32770", null);
            if (dialogo == IntPtr.Zero)
                return null;

            GetWindowThreadProcessId(dialogo, out int proceso);
            if (proceso != Environment.ProcessId)
                return null;

            var texto = new StringBuilder(2000);
            GetDlgItemText(dialogo, 0xFFFF, texto, texto.Capacity);
            PostMessage(dialogo, 0x0010 /* WM_CLOSE */, IntPtr.Zero, IntPtr.Zero);
            return texto.ToString();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string clase, string? titulo);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr ventana, out int proceso);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetDlgItemText(IntPtr dialogo, int control, StringBuilder texto, int maximo);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr ventana, int mensaje, IntPtr w, IntPtr l);

        /// <summary>Comienzo del único mensaje que la prueba espera. Se borra al aparecer.</summary>
        private volatile string? _mensajeEsperado;

        private void EnHiloDeInterfaz(Action accion)
        {
            Exception? error = null;
            var hilo = new Thread(() =>
            {
                try
                {
                    SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                    accion();
                }
                catch (Exception ex) { error = ex; }
                finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            hilo.SetApartmentState(ApartmentState.STA);
            hilo.Start();

            // Un MessageBox bloquearía la prueba para siempre: se cierra y se considera un fallo.
            var mensajes = new List<string>();
            while (!hilo.Join(200))
            {
                if (CerrarMensaje() is not string texto)
                    continue;

                if (_mensajeEsperado is string esperado && texto.StartsWith(esperado))
                    _mensajeEsperado = null;
                else
                    mensajes.Add(texto);
            }
            Assert.True(_mensajeEsperado == null || error != null, "No ha aparecido el mensaje: " + _mensajeEsperado);

            Assert.True(mensajes.Count == 0, "La aplicación ha mostrado: " + string.Join(" | ", mensajes) + "\n" + error);
            if (error != null)
                ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
