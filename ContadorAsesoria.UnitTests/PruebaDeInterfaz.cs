using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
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
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>
    /// Prueba con la ventana real (fuera de la pantalla) y datos inventados en una carpeta temporal.
    /// Con la variable CAPTURAS guarda además imágenes de cada pantalla en esa carpeta.
    ///
    /// Las clases que hereden de esta llevan [Collection("Gestión en curso")]: comparten la configuración y
    /// los datos en memoria, así que no se pueden ejecutar a la vez.
    /// </summary>
    public abstract class PruebaDeInterfaz : IDisposable
    {
        private readonly ITestOutputHelper _salida;
        private readonly string _enCursoAnterior = GestionPendiente.Carpeta;

        protected string Carpeta { get; } = Directory.CreateTempSubdirectory("contador").FullName;
        protected string Resultados => Path.Combine(Carpeta, "resultados.txt");

        protected PruebaDeInterfaz(ITestOutputHelper salida)
        {
            _salida = salida;
            GestionPendiente.Carpeta = Path.Combine(Carpeta, "en_curso");
        }

        public void Dispose()
        {
            GestionPendiente.Carpeta = _enCursoAnterior;
            File.Delete(Archivos.RutaConfiguracion);
            Directory.Delete(Carpeta, recursive: true);
        }

        // ------------------------------------------------------------
        //  Datos y ventana
        // ------------------------------------------------------------

        /// <summary>Configuración que apunta a los archivos de la carpeta temporal.</summary>
        protected void Configurar(Action<Configuration.Configuration>? cambios = null)
        {
            var configuracion = new Configuration.Configuration
            {
                usuario = "prueba",
                ruta_archivo_resultados = Resultados,
                ruta_archivo_empresas = Path.Combine(Carpeta, "empresas.txt"),
                ruta_archivo_tipos = Path.Combine(Carpeta, "tipos.txt")
            };
            cambios?.Invoke(configuracion);
            File.WriteAllText(Archivos.RutaConfiguracion, Newtonsoft.Json.JsonConvert.SerializeObject(configuracion));
        }

        /// <summary>
        /// Los mismos datos inventados que las capturas del diseño, para compararlas. "Hoy" es
        /// <paramref name="hoy"/>; en el diseño, el martes 22 de diciembre de 2026.
        /// </summary>
        protected void CrearDatosDelDiseño(DateTime hoy)
        {
            string[] empresas =
            {
                "ACD\tAcademia Delta", "AGR\tAgrícola Montenegro", "OLI\tBar Los Olivos", "CDS\tClínica Dental Sáez",
                "CM14\tComunidad Calle Mayor 14", "CPN\tComunidad Plaza Nueva 3", "PEÑ\tConstrucciones Peñalver",
                "ELE\tElectricidad Robles", "EST\tEstanco Alameda", "FER\tFerretería Montalbán", "FLO\tFloristería Jazmín",
                "GES\tGestora Costa Norte", "HOS\tHostal El Puente", "OPT\tÓptica Herrero", "ESP\tPanadería La Espiga",
                "PEL\tPeluquería Conde", "TRM\tTalleres Ruiz Molina", "TIG\tTransportes Iglesias", "VIV\tViveros del Sur"
            };
            string Nif(int i) => (i == 6 ? "A" : "B") + (i + 1).ToString("00000000");
            string[] tipos =
            {
                "ALT\tAltas y bajas", "CONS\tConsulta", "CON\tContabilidad", "ESC\tEscrituras",
                "IVA\tIVA trimestral", "NOM\tNóminas", "REN\tRenta", "SOC\tSociedades"
            };
            File.WriteAllLines(Path.Combine(Carpeta, "empresas.txt"), empresas.Select((e, i) => e + "\t" + Nif(i)));
            File.WriteAllLines(Path.Combine(Carpeta, "tipos.txt"), tipos);

            var lineas = new List<string> { Gestion.Cabecera };
            void G(int dias, string empresa, string tipo, bool cobrar, string comentario, params string[] horas)
            {
                int e = Array.FindIndex(empresas, x => x.StartsWith(empresa + "\t"));
                var puntos = horas.Select(h => hoy.Date.AddDays(-dias) + TimeSpan.Parse(h)).ToList();
                var gestion = new Gestion
                {
                    Usuario = "prueba",
                    Empresa = new Empresa { Nombre = empresas[e].Split('\t')[1], NIF = Nif(e) },
                    Tipo = new Tipo { Nombre = tipos.Single(x => x.StartsWith(tipo + "\t")).Split('\t')[1] },
                    Cobrar = cobrar,
                    Comentario = comentario
                };
                gestion.CambiarTiempos(puntos[0], puntos[^1], Enumerable.Range(0, puntos.Count / 2 - 1)
                    .Select(i => new Pausa { FechaInicio = puntos[2 * i + 1], FechaFin = puntos[2 * i + 2] }).ToList());
                var campos = gestion.ALinea().Split('\t');
                campos[1] = lineas.Count.ToString();
                lineas.Add(string.Join('\t', campos));
            }

            G(4, "PEÑ", "CON", true, "Conciliación del banco", "16:02:00", "17:40:19");
            G(4, "HOS", "ALT", false, "", "13:10:00", "13:32:50");
            G(1, "VIV", "CON", true, "", "9:02:00", "10:00:00", "10:15:00", "11:10:44");
            G(1, "ACD", "REN", true, "", "12:05:00", "13:29:08");
            G(1, "OPT", "NOM", true, "Dos horas extra de Marta", "16:40:00", "17:31:26");
            G(0, "TRM", "NOM", true, "", "8:34:00", "9:12:11");
            G(0, "OLI", "CONS", false, "Horario de festivos", "9:15:00", "9:27:03");
            G(0, "PEÑ", "IVA", true, "Falta la factura de noviembre", "9:30:00", "10:10:00", "10:32:00", "11:05:22");
            G(0, "ESP", "ALT", true, "Baja por maternidad", "11:08:00", "11:20:40");
            G(0, "CDS", "CON", true, "", "11:24:00", "12:02:05");
            G(0, "TIG", "IVA", true, "", "12:26:00", "13:08:17");
            File.WriteAllLines(Resultados, lineas, new UTF8Encoding(true));
        }

        /// <summary>Abre la aplicación con la configuración que haya. Al terminar hay que cerrarla.</summary>
        protected static MainWindow AbrirVentana(double ancho, double alto)
        {
            var ventana = new MainWindow { Left = -20000, Top = 0, ShowInTaskbar = false, ShowActivated = false };
            Assert.False(ventana.ArranqueCancelado);
            ventana.Show();
            (ventana.Width, ventana.Height) = (ancho, alto);
            Esperar(() => ventana.IsLoaded);
            return ventana;
        }

        // ------------------------------------------------------------
        //  Utilidades
        // ------------------------------------------------------------

        protected T Medir<T>(string nombre, int maximoMs, Func<T> accion)
        {
            var reloj = Stopwatch.StartNew();
            T resultado = accion();
            _salida.WriteLine($"{nombre}: {reloj.ElapsedMilliseconds} ms");
            Assert.True(reloj.ElapsedMilliseconds < maximoMs, $"{nombre}: {reloj.ElapsedMilliseconds} ms (máximo {maximoMs})");
            return resultado;
        }

        protected static T Campo<T>(object objeto, string nombre) where T : class =>
            Assert.IsAssignableFrom<T>(objeto.GetType().GetField(nombre, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(objeto));

        protected static void Invocar(object objeto, string metodo, params object?[] args) =>
            objeto.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(objeto, args);

        /// <summary>Texto de un TextBlock formado por trozos con distinto aspecto: su propiedad Text está vacía.</summary>
        protected static string TextoDe(TextBlock bloque) => string.Concat(bloque.Inlines.OfType<Run>().Select(r => r.Text));

        /// <summary>Procesa todo lo pendiente en el hilo de interfaz (enlaces, medida, dibujo).</summary>
        protected static void Vaciar() =>
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        protected static void Esperar(Func<bool> condicion)
        {
            var reloj = Stopwatch.StartNew();
            while (!condicion())
            {
                Assert.True(reloj.ElapsedMilliseconds < 15_000, "La interfaz no ha llegado al estado esperado.");
                Vaciar();
                Thread.Sleep(1);
            }
        }

        protected static void Capturar(Window ventana, string nombre)
        {
            string? carpeta = Environment.GetEnvironmentVariable("CAPTURAS");
            if (string.IsNullOrEmpty(carpeta))
                return;

            Vaciar();
            var contenido = (FrameworkElement)ventana.Content;
            var margen = contenido.Margin;
            var tamaño = contenido.LayoutTransform.TransformBounds(new Rect(contenido.RenderSize));
            var imagen = new RenderTargetBitmap((int)(tamaño.Width + margen.Left + margen.Right),
                (int)(tamaño.Height + margen.Top + margen.Bottom), 96, 96, PixelFormats.Pbgra32);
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
            // Windows crea la ventana antes de ponerle el texto.
            for (int i = 0; i < 40 && GetDlgItemText(dialogo, 0xFFFF, texto, texto.Capacity) == 0; i++)
                Thread.Sleep(25);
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

        /// <summary>Comienzo del título del único mensaje que la prueba espera. Se borra al aparecer.</summary>
        protected volatile string? MensajeEsperado;

        /// <summary>Nombre con el que se captura el mensaje esperado.</summary>
        protected string? CapturaDelMensaje;

        /// <summary>La prueba contesta ella misma a los mensajes: ver <see cref="Contestar"/>.</summary>
        private bool _contesta;

        private readonly List<string> _mensajes = new();
        private static PruebaDeInterfaz? _actual;

        /// <summary>Un mensaje esperaría para siempre: se cierra y, si no se esperaba, la prueba falla.</summary>
        private void AlMostrarMensaje(Mensaje mensaje)
        {
            if (_contesta)
                return;

            string texto = string.Join(" | ", new[] { "TituloText", "TextoText", "RutaText", "DetalleText" }.Select(n => ((TextBlock)mensaje.FindName(n)).Text));
            _salida.WriteLine("Mensaje: " + texto);
            if (MensajeEsperado is string esperado && texto.StartsWith(esperado))
                MensajeEsperado = null;
            else
                _mensajes.Add(texto);

            mensaje.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                if (CapturaDelMensaje is string captura)
                    Capturar(mensaje, captura);
                CapturaDelMensaje = null;
                mensaje.Close();
            }));
        }

        /// <summary>Hace algo que muestra un mensaje y pulsa uno de sus botones.</summary>
        protected void Contestar(Action abrir, string boton, string? captura = null, Action<Mensaje>? antes = null)
        {
            Exception? error = null;
            _contesta = true;
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                var mensaje = Application.Current.Windows.OfType<Mensaje>().Single();
                try
                {
                    antes?.Invoke(mensaje);
                    if (captura != null)
                        Capturar(mensaje, captura);
                    _contesta = false;
                    Invocar(mensaje, boton, null, null);
                }
                catch (Exception ex)
                {
                    error = ex;
                    mensaje.Close();
                }
            }));
            abrir();
            _contesta = false;
            Assert.Null(error);
        }

        // ------------------------------------------------------------
        //  Hilo de interfaz
        // ------------------------------------------------------------

        /// <summary>Uno para todas las pruebas: solo puede haber una Application por proceso.</summary>
        private static readonly Lazy<Dispatcher> Interfaz = new(() =>
        {
            Dispatcher? dispatcher = null;
            using var listo = new ManualResetEventSlim();
            var hilo = new Thread(() =>
            {
                dispatcher = Dispatcher.CurrentDispatcher;
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));

                // Una Application normal con el tema: la clase App abriría su propia ventana al arrancar.
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("/ContadorAsesoria;component/Themes/Theme.xaml", UriKind.Relative)
                });
                EventManager.RegisterClassHandler(typeof(Mensaje), FrameworkElement.LoadedEvent,
                    new RoutedEventHandler((mensaje, _) => _actual?.AlMostrarMensaje((Mensaje)mensaje)));
                dispatcher.BeginInvoke(listo.Set);
                Dispatcher.Run();
            }) { IsBackground = true };
            hilo.SetApartmentState(ApartmentState.STA);
            hilo.Start();
            listo.Wait();
            return dispatcher!;
        });

        protected void EnHiloDeInterfaz(Action accion)
        {
            Exception? error = null;
            _actual = this;
            var operacion = Interfaz.Value.BeginInvoke(() =>
            {
                try { accion(); }
                catch (Exception ex) { error = ex; }
                finally
                {
                    // Lo que se quede abierto por un fallo no puede estropear la prueba siguiente.
                    foreach (var ventana in Application.Current.Windows.Cast<Window>().ToList())
                    {
                        if (ventana is GestionEnCurso)
                            Invocar(ventana, "Aplicacion_SessionEnding", null, null);
                        ventana.Close();
                    }
                }
            });

            // Ya no se usan los MessageBox de Windows: si sale alguno, se cierra y es un fallo.
            while (operacion.Wait(TimeSpan.FromMilliseconds(200)) != DispatcherOperationStatus.Completed)
            {
                if (CerrarMensaje() is string texto)
                    _mensajes.Add("[de Windows] " + texto);
            }
            Assert.True(MensajeEsperado == null || error != null, "No ha aparecido el mensaje: " + MensajeEsperado);

            Assert.True(_mensajes.Count == 0, "La aplicación ha mostrado: " + string.Join("\n", _mensajes) + "\n" + error);
            if (error != null)
                ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
