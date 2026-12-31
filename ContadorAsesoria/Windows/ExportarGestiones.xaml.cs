using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Windows.Utils;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ContadorAsesoria.Windows
{
    /// <summary>Guarda en un Excel o un CSV, o copia, las gestiones que muestra la pantalla Gestiones, con todos sus datos.</summary>
    public partial class ExportarGestiones : Window
    {
        private const int FilasDeVista = 5;

        /// <summary>Parte del ancho de la ventana principal que ocupa esta.</summary>
        private const double ParteDelAncho = 0.85;

        private readonly IReadOnlyList<Gestion> _todas;
        private readonly IReadOnlyList<Gestion> _nuevas;
        private readonly IReadOnlyList<Gestion> _pagina;

        /// <summary>Lo que se ve "Copiado" en el botón antes de volver a su texto.</summary>
        private readonly DispatcherTimer _copiado = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };

        private IReadOnlyList<Gestion> Elegidas => NuevasRB.IsChecked == true ? _nuevas : PaginaRB.IsChecked == true ? _pagina : _todas;

        /// <param name="todas">Las que cumplen el filtro, en el orden de la tabla.</param>
        /// <param name="nuevas">De ellas, las que no se han exportado antes.</param>
        /// <param name="pagina">Las de la página que se está viendo.</param>
        public ExportarGestiones(IReadOnlyList<Gestion> todas, IReadOnlyList<Gestion> nuevas, IReadOnlyList<Gestion> pagina, FiltroGestiones filtro, Window dueña)
        {
            InitializeComponent();
            Owner = dueña;
            _todas = todas;
            _nuevas = nuevas;
            _pagina = pagina;

            // El zoom amplía la tarjeta después: se descuenta para que ocupe lo mismo con cualquiera.
            Tarjeta.Width = dueña.ActualWidth * ParteDelAncho / Zoom.Escala;

            // Mientras no se haya exportado ninguna serían todas: la opción sobra.
            NuevasRB.Content = $"Solo las no exportadas ({nuevas.Count})";
            NuevasRB.Visibility = Ver(nuevas.Count < todas.Count);
            NuevasRB.IsEnabled = nuevas.Count > 0;
            NuevasRB.IsChecked = nuevas.Count > 0 && nuevas.Count < todas.Count;
            TodasRB.Content = $"{(filtro.EstaVacio ? "Todas las gestiones" : "Todas las que cumplen los filtros")} ({todas.Count})";
            PaginaRB.Content = $"Solo las de esta página ({pagina.Count})";
            PaginaRB.Visibility = Ver(pagina.Count < todas.Count);
            FiltrosText.Text = $"Filtros: {filtro.Descripcion}";
            FiltrosText.Visibility = Ver(!filtro.EstaVacio);

            NuevasRB.Checked += (_, _) => MostrarVista();
            TodasRB.Checked += (_, _) => MostrarVista();
            PaginaRB.Checked += (_, _) => MostrarVista();
            MostrarVista();
            Loaded += (_, _) => GuardarBtn.Focus();
            _copiado.Tick += (_, _) => MostrarCopiado(false);
            Closed += (_, _) => _copiado.Stop();
        }

        private static Visibility Ver(bool si) => si ? Visibility.Visible : Visibility.Collapsed;

        // ------------------------------------------------------------
        //  Vista previa
        // ------------------------------------------------------------

        private void MostrarVista()
        {
            // Lo copiado ya no es lo elegido.
            MostrarCopiado(false);

            int repetidas = Elegidas.Except(_nuevas).Count();
            ExportadasText.Text = repetidas == Elegidas.Count ? "Ya se han exportado todas antes."
                : repetidas == 1 ? "Una de ellas ya se ha exportado antes."
                : $"{repetidas} de ellas ya se han exportado antes.";
            ExportadasText.Visibility = Ver(repetidas > 0);

            var filas = Elegidas.Take(FilasDeVista).Select(g => g.Campos).Prepend(Gestion.Cabecera.Split('\t')).ToList();
            // Cada pausa ocupa una columna: a partir de la segunda no tienen título, como en el archivo.
            int columnas = filas.Max(f => f.Length);

            VistaGrid.Children.Clear();
            VistaGrid.RowDefinitions.Clear();
            VistaGrid.ColumnDefinitions.Clear();
            for (int c = 0; c < columnas; c++)
                VistaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            // La última llega hasta el borde, para que las líneas también.
            VistaGrid.ColumnDefinitions[^1].Width = new GridLength(1, GridUnitType.Star);

            for (int f = 0; f < filas.Count; f++)
            {
                VistaGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
                for (int c = 0; c < columnas; c++)
                    AñadirCelda(f, c, c < filas[f].Length ? filas[f][c] : "", ultima: f == filas.Count - 1);
            }

            PieText.Text = (Elegidas.Count > FilasDeVista ? $"Primeras {FilasDeVista} de {Elegidas.Count}. " : "")
                + "Están todos los datos de cada gestión: desplace la tabla para ver las pausas.";
        }

        private void AñadirCelda(int fila, int columna, string texto, bool ultima)
        {
            bool cabecera = fila == 0;
            var celda = new Border
            {
                Padding = new Thickness(12, 0, 12, 0),
                BorderBrush = (Brush)FindResource(cabecera ? "TextBrush" : "LineaSuaveBrush"),
                BorderThickness = new Thickness(0, 0, 0, ultima ? 0 : 1),
                Child = new TextBlock
                {
                    Text = texto,
                    FontSize = 14,
                    FontWeight = cabecera ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = (Brush)FindResource(cabecera ? "MutedBrush" : "TextBrush"),
                    MaxWidth = 320,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            };
            Grid.SetRow(celda, fila);
            Grid.SetColumn(celda, columna);
            VistaGrid.Children.Add(celda);
        }

        // ------------------------------------------------------------
        //  Exportar
        // ------------------------------------------------------------

        private void GuardarExcel_Click(object sender, RoutedEventArgs e) =>
            Guardar("Excel", ".xlsx", "Libro de Excel (*.xlsx)|*.xlsx", Exportacion.GuardarExcel);

        private void GuardarCsv_Click(object sender, RoutedEventArgs e) =>
            Guardar("CSV", ".csv", "CSV (*.csv)|*.csv", Exportacion.GuardarCsv);

        private void Guardar(string formato, string extension, string filtro, Action<string, IEnumerable<Gestion>> escribir)
        {
            var dialogo = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Guardar gestiones",
                FileName = $"gestiones {DateTime.Today:yyyy-MM-dd}{extension}",
                DefaultExt = extension,
                Filter = filtro
            };

            if (dialogo.ShowDialog(this) == true
                && Mensaje.Intentar("No se ha podido guardar el archivo", () => escribir(dialogo.FileName, Elegidas), this))
            {
                AnotarExportadas();
                MostrarGuardado(formato, dialogo.FileName);
            }
        }

        private void Copiar_Click(object sender, RoutedEventArgs e)
        {
            // El de Windows Forms insiste si otro programa está usando el portapapeles.
            if (Mensaje.Intentar("No se ha podido copiar al portapapeles",
                    () => System.Windows.Forms.Clipboard.SetDataObject(Exportacion.TextoParaCopiar(Elegidas), true, 10, 50), this))
            {
                AnotarExportadas();
                MostrarCopiado(true);
            }
        }

        /// <summary>Las opciones de esta ventana no cambian: lo recién copiado todavía se puede guardar, o al revés.</summary>
        private void AnotarExportadas()
        {
            DateTime ahora = DateTime.Now;
            Mensaje.Intentar("La exportación está hecha, pero no se ha podido anotar",
                () => Exportadas.Anotar(Global.GlobalConfiguration.ruta_archivo_resultados, Elegidas, ahora), this);
        }

        /// <summary>Cambia un momento el botón por un ✓ que aparece creciendo. La ventana sigue abierta.</summary>
        private void MostrarCopiado(bool copiado)
        {
            _copiado.Stop();
            CopiarPanel.Visibility = copiado ? Visibility.Hidden : Visibility.Visible;
            CopiadoPanel.Visibility = copiado ? Visibility.Visible : Visibility.Hidden;
            if (!copiado)
                return;

            _copiado.Start();
            // Windows permite quitar las animaciones.
            if (SystemParameters.ClientAreaAnimation)
            {
                var crecer = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(350)) { EasingFunction = new BackEase { Amplitude = 0.6 } };
                CopiadoEscala.BeginAnimation(ScaleTransform.ScaleXProperty, crecer);
                CopiadoEscala.BeginAnimation(ScaleTransform.ScaleYProperty, crecer);
            }
        }

        private void MostrarGuardado(string formato, string ruta)
        {
            HechoText.Text = Elegidas.Count == 1 ? $"1 gestión guardada en {formato}" : $"{Elegidas.Count} gestiones guardadas en {formato}";
            RutaText.Text = ruta;

            // Al encoger, la ventana se queda centrada donde estaba.
            double alto = ActualHeight;
            ElegirPanel.Visibility = Visibility.Collapsed;
            HechoPanel.Visibility = Visibility.Visible;
            UpdateLayout();
            Top += (alto - ActualHeight) / 2;
            AbrirBtn.Focus();
        }

        private void Abrir_Click(object sender, RoutedEventArgs e)
        {
            string ruta = RutaText.Text;
            if (Mensaje.Intentar("No se ha podido abrir el archivo", () => AbrirEnExcel(ruta), this))
                Close();
        }

        private static void AbrirEnExcel(string ruta)
        {
            try
            {
                Process.Start(new ProcessStartInfo("excel.exe", $"\"{ruta}\"") { UseShellExecute = true });
            }
            catch (Win32Exception)
            {
                // Sin Excel, con el programa que abra ese tipo de archivo en este equipo.
                Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
            }
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();
    }
}
