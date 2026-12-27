using ContadorAsesoria.Model;
using NLog;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ContadorAsesoria.Windows.Utils
{
    /// <summary>Errores y preguntas con el aspecto de la aplicación, en lugar de los MessageBox de Windows.</summary>
    public partial class Mensaje : Window
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private MessageBoxResult _respuesta;

        private Mensaje(string titulo, string texto, string? ruta, string? detalle, bool error, string si, string? no, bool cancelar)
        {
            InitializeComponent();

            Title = TituloText.Text = titulo;
            IconoPanel.Visibility = Ver(error);
            TextoText.Text = texto;
            TextoText.Visibility = Ver(texto.Length > 0);
            RutaText.Text = ruta;
            RutaPanel.Visibility = Ver(ruta != null);
            DetalleText.Text = detalle;
            DetallePanel.Visibility = Ver(!string.IsNullOrWhiteSpace(detalle));
            SiBtn.Content = si;
            NoBtn.Content = no;
            NoBtn.Visibility = Ver(no != null);
            CancelarBtn.Visibility = Ver(cancelar);

            // Escape y Alt+F4 responden lo que no cambia nada.
            Button salida = cancelar ? CancelarBtn : no != null ? NoBtn : SiBtn;
            salida.IsCancel = true;
            _respuesta = cancelar ? MessageBoxResult.Cancel : MessageBoxResult.No;

            // En una pregunta el foco empieza también ahí; en un error, en la solución.
            Loaded += (_, _) => (error ? SiBtn : salida).Focus();
        }

        private static Visibility Ver(bool si) => si ? Visibility.Visible : Visibility.Collapsed;

        /// <summary>
        /// Muestra el mensaje y espera la respuesta: Yes, No o Cancel. Sale sobre <paramref name="dueña"/>
        /// o, sin indicarla, sobre la ventana principal; si no se ve, en el centro de la pantalla.
        /// </summary>
        /// <param name="detalle">Texto técnico. Queda detrás de "Ver detalle".</param>
        /// <param name="error">False en las preguntas que no vienen de un fallo.</param>
        public static MessageBoxResult Mostrar(string titulo, string texto = "", string? ruta = null, string? detalle = null, bool error = true,
            string si = "Entendido", string? no = null, bool cancelar = false, Window? dueña = null)
        {
            var mensaje = new Mensaje(titulo, texto, ruta, detalle, error, si, no, cancelar);
            dueña ??= Global.mainWindow;
            if (dueña is { IsVisible: true } && dueña.WindowState != WindowState.Minimized)
            {
                mensaje.Owner = dueña;
                mensaje.Topmost = dueña.Topmost;
                mensaje.ShowInTaskbar = false;
                mensaje.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                mensaje.Topmost = true;
                mensaje.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            MostrarConVelo(mensaje);
            return mensaje._respuesta;
        }

        /// <summary>Avisa de un fallo explicando, si se sabe, qué ha pasado.</summary>
        public static void Error(string titulo, Exception ex, string? texto = null, string boton = "Entendido") =>
            Mostrar(titulo, texto ?? Explicar(ex), detalle: ex.Message, si: boton);

        /// <summary>
        /// Hace algo que puede fallar, como guardar en un archivo que está abierto en Excel, y si falla deja
        /// volver a intentarlo. Devuelve false si el usuario lo deja: lo que hubiera escrito sigue en pantalla.
        /// </summary>
        public static bool Intentar(string titulo, Action accion, Window? dueña = null)
        {
            while (true)
            {
                try
                {
                    accion();
                    return true;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, titulo);
                    if (!Reintentar(titulo, ex, "Cancelar", dueña))
                        return false;
                }
            }
        }

        public static bool Reintentar(string titulo, Exception ex, string otraOpcion, Window? dueña = null) =>
            Mostrar(titulo, Explicar(ex), detalle: ex.Message, si: "Volver a intentarlo", no: otraOpcion, dueña: dueña) == MessageBoxResult.Yes;

        /// <summary>Lo que el usuario puede hacer. Vacío si no se reconoce el fallo: queda el detalle.</summary>
        public static string Explicar(Exception ex)
        {
            // 32 y 33: en uso por otro programa. 1175 a 1177: no se ha podido sustituir el archivo.
            int codigo = ex.HResult & 0xFFFF;
            return ex switch
            {
                FileNotFoundException or DirectoryNotFoundException => "No se encuentra el archivo. Compruebe la ruta en Configuración.",
                IOException when codigo is 32 or 33 or (>= 1175 and <= 1177) =>
                    "El archivo está abierto en otro programa, como Excel. Ciérrelo y vuelva a intentarlo.",
                UnauthorizedAccessException =>
                    "El archivo está abierto en otro programa, como Excel, o no hay permiso para escribir en él.",
                _ => ""
            };
        }

        /// <summary>Muestra un diálogo atenuando la ventana principal, si es la que queda detrás.</summary>
        public static void MostrarConVelo(Window dialogo)
        {
            if (dialogo.Owner is not MainWindow { Content: Grid fondo })
            {
                dialogo.ShowDialog();
                return;
            }

            var velo = new Rectangle { Fill = (Brush)fondo.FindResource("TextBrush"), Opacity = 0.5 };
            Grid.SetRowSpan(velo, Math.Max(1, fondo.RowDefinitions.Count));
            Panel.SetZIndex(velo, 1);
            fondo.Children.Add(velo);
            try
            {
                dialogo.ShowDialog();
            }
            finally
            {
                fondo.Children.Remove(velo);
            }
        }

        private void VerDetalleBtn_Click(object sender, RoutedEventArgs e)
        {
            bool abrir = DetalleBorder.Visibility != Visibility.Visible;
            DetalleBorder.Visibility = Ver(abrir);
            VerDetalleBtn.Content = abrir ? "Ocultar detalle" : "Ver detalle";
        }

        private void SiBtn_Click(object sender, RoutedEventArgs e) => Responder(MessageBoxResult.Yes);

        private void NoBtn_Click(object sender, RoutedEventArgs e) => Responder(MessageBoxResult.No);

        private void CancelarBtn_Click(object sender, RoutedEventArgs e) => Responder(MessageBoxResult.Cancel);

        private void Responder(MessageBoxResult respuesta)
        {
            _respuesta = respuesta;
            Close();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
    }
}
