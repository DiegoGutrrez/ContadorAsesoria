using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views.Seguimiento;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Xunit;
using Xunit.Abstractions;

namespace ContadorAsesoria.UnitTests
{
    /// <summary>Seguimiento con los datos del diseño: hoy es el martes 22 de diciembre de 2026 a las 13:20.</summary>
    [Collection("Gestión en curso")]
    public sealed class SeguimientoUiTests : PruebaDeInterfaz
    {
        private static readonly DateTime Hoy = new(2026, 12, 22);

        public SeguimientoUiTests(ITestOutputHelper salida) : base(salida) { }

        private void Probar(Action<MainWindow, SeguimientoView> prueba, Action? preparar = null, double ancho = 1280) => EnHiloDeInterfaz(() =>
        {
            SeguimientoView.Ahora = () => Hoy.AddHours(13).AddMinutes(20);
            try
            {
                CrearDatosDelDiseño(Hoy);
                preparar?.Invoke();
                Configurar();
                var ventana = AbrirVentana(ancho, 900);
                var menu = (RadioButton)((Grid)ventana.Content).Children.OfType<Header>().Single().FindName("SeguimientoMenuItem");
                menu.IsChecked = true; // sin clic, como un lector de pantalla
                (ventana.Width, ventana.Height) = (ancho, 900);
                var vista = Campo<SeguimientoView>(ventana, "seguimientoView");
                Esperar(() => ((TextBlock)vista.FindName("TituloText")).Text.Length > 0);
                Vaciar();
                prueba(ventana, vista);
                ventana.Close();
            }
            finally
            {
                SeguimientoView.Ahora = () => DateTime.Now;
            }
        });

        private static string Titulo(SeguimientoView vista) => ((TextBlock)vista.FindName("TituloText")).Text;

        private static List<FilaSeguimiento> Filas(SeguimientoView vista) =>
            ((StackPanel)vista.FindName("FilasPanel")).Children.OfType<FilaSeguimiento>().ToList();

        private static EditorGestion? Editor(SeguimientoView vista) =>
            ((StackPanel)vista.FindName("FilasPanel")).Children.OfType<EditorGestion>().SingleOrDefault();

        private static List<Button> Dias(SeguimientoView vista) => ((StackPanel)vista.FindName("DiasPanel")).Children.OfType<Button>().ToList();

        private static void Pulsar(Button boton)
        {
            Assert.True(boton.IsEnabled);
            boton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Vaciar();
        }

        private static void Pulsar(FrameworkElement dueño, string boton) => Pulsar((Button)dueño.FindName(boton));

        private static EditorGestion Abrir(SeguimientoView vista, string empresa)
        {
            Pulsar(Filas(vista).Single(f => f.Gestion.Empresa.Nombre == empresa), "FilaBtn");
            return Assert.IsType<EditorGestion>(Editor(vista));
        }

        private static string TextoVisible(ComboBox lista)
        {
            var elegido = (ContentPresenter)lista.Template.FindName("Elegido", lista);
            return ((TextBlock)System.Windows.Media.VisualTreeHelper.GetChild(elegido, 0)).Text;
        }

        private static string Texto(FrameworkElement dueño, string nombre) => ((TextBlock)dueño.FindName(nombre)).Text;

        [Fact]
        public void Gestiones_de_cada_dia() => Probar((ventana, vista) =>
        {
            Assert.Equal("Martes, 22 de diciembre", Titulo(vista));
            Assert.Equal(new[] { "Talleres Ruiz Molina", "Bar Los Olivos", "Construcciones Peñalver", "Panadería La Espiga", "Clínica Dental Sáez", "Transportes Iglesias" },
                Filas(vista).Select(f => f.Gestion.Empresa.Nombre));
            Assert.Equal("1:13", Texto(Filas(vista)[2], "TiempoText"));
            Assert.Equal("No cobrar", Texto(Filas(vista)[1], "CobrarText"));
            Assert.Equal(new[] { true, true, false, false, false }, Dias(vista).Select(d => d.IsEnabled));
            Assert.False(((Button)vista.FindName("HoyBtn")).IsEnabled);
            Assert.False(((Button)vista.FindName("SiguienteBtn")).IsEnabled);
            Capturar(ventana, "50_seguimiento");

            Pulsar(vista, "AnteriorBtn");
            Assert.Equal("Viernes, 18 de diciembre", Titulo(vista));
            Assert.Equal(2, Filas(vista).Count);
            Pulsar(Dias(vista)[0]);
            Assert.Empty(Filas(vista));
            Assert.Equal(Visibility.Visible, ((FrameworkElement)vista.FindName("VacioPanel")).Visibility);
            Capturar(ventana, "51_seguimiento_vacio");
            Pulsar(vista, "HoyBtn");
            Assert.Equal(6, Filas(vista).Count);
        });

        [Fact]
        public void Modificar_y_guardar() => Probar((ventana, vista) =>
        {
            string[] antes = File.ReadAllLines(Resultados);
            var editor = Abrir(vista, "Construcciones Peñalver");
            Capturar(ventana, "52_editor");
            Assert.Equal("Construcciones Peñalver", TextoVisible((ComboBox)editor.FindName("EmpresaCB")));
            Assert.False(((Button)editor.FindName("GuardarBtn")).IsEnabled);

            // El borrador sin tocar nada es la misma línea.
            Assert.Equal(antes[8], string.Join('\t', editor.Borrador().ALinea()));

            // La fila va cambiando con lo que se edita.
            var fila = Filas(vista)[2];
            ((ComboBox)editor.FindName("TipoCB")).SelectedItem = DataStore.Instance.Tipos.Single(t => t.Nombre == "Renta");
            ((CheckBox)editor.FindName("CobrarCB")).IsChecked = false;
            ((CheckBox)editor.FindName("CobrarCB")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            var regla = (ReglaTiempos)editor.FindName("Regla");
            regla.Tiempos.MoverMinutos(regla.Tiempos.Fin, 10);
            Invocar(editor, "Actualizar");
            Assert.Equal("Renta", Texto(fila, "TipoText"));
            Assert.Equal("No cobrar", Texto(fila, "CobrarText"));
            Assert.Equal("1:23", Texto(fila, "TiempoText"));
            Capturar(ventana, "53_editor_cambiado");

            // Con cambios a medias no se sale: se avisa.
            Pulsar(Filas(vista)[0], "FilaBtn");
            Assert.Same(editor, Editor(vista));
            Assert.Equal(Visibility.Visible, ((FrameworkElement)editor.FindName("AvisoText")).Visibility);
            Pulsar(Dias(vista)[0]);
            Assert.Equal("Martes, 22 de diciembre", Titulo(vista));
            Capturar(ventana, "54_editor_aviso");

            Pulsar(editor, "GuardarBtn");
            Esperar(() => Editor(vista) == null && Texto(Filas(vista)[2], "TipoText") == "Renta");
            string[] despues = File.ReadAllLines(Resultados);
            Assert.Equal(antes.Where((_, i) => i != 8), despues.Where((_, i) => i != 8));
            Assert.Contains("Renta", despues[8]);
            Assert.Contains("1:23:22", despues[8]);
        });

        [Fact]
        public void Cancelar_deja_todo_como_estaba() => Probar((_, vista) =>
        {
            string antes = File.ReadAllText(Resultados);
            var editor = Abrir(vista, "Bar Los Olivos");
            ((TextBox)editor.FindName("ComentarioTB")).Text = "Otro";
            Assert.True(editor.HayCambios);
            Pulsar(editor, "CancelarBtn");
            Assert.Null(Editor(vista));
            Assert.Equal(antes, File.ReadAllText(Resultados));

            // Sin cambios, al pulsar la fila otra vez se cierra, y al pulsar otra se abre esa.
            Abrir(vista, "Bar Los Olivos");
            var otro = Abrir(vista, "Panadería La Espiga");
            Assert.Equal("Panadería La Espiga", otro.Borrador().Empresa.Nombre);
            Pulsar(Filas(vista)[3], "FilaBtn");
            Assert.Null(Editor(vista));
        });

        [Fact]
        public void Eliminar_pide_confirmacion() => Probar((ventana, vista) =>
        {
            string[] antes = File.ReadAllLines(Resultados);
            var editor = Abrir(vista, "Bar Los Olivos");
            Pulsar(editor, "EliminarBtn");
            Capturar(ventana, "55_editor_eliminar");
            var confirmar = (FrameworkElement)editor.FindName("ConfirmarPanel");
            Assert.True(confirmar.DesiredSize.Width > 300 && confirmar.ActualWidth <= ((FrameworkElement)confirmar.Parent).ActualWidth, "La confirmación sale cortada.");
            Pulsar(editor, "NoEliminarBtn");
            Assert.Equal(antes, File.ReadAllLines(Resultados));

            Pulsar(editor, "EliminarBtn");
            Pulsar(editor, "SiEliminarBtn");
            Esperar(() => Filas(vista).Count == 5);
            Assert.Equal(antes.Where((_, i) => i != 7), File.ReadAllLines(Resultados));
        });

        [Fact]
        public void Con_el_archivo_ocupado_no_se_pierde_lo_escrito() => Probar((_, vista) =>
        {
            var editor = Abrir(vista, "Bar Los Olivos");
            ((TextBox)editor.FindName("ComentarioTB")).Text = "Otro";
            using (File.Open(Resultados, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                MensajeEsperado = "No se ha podido guardar la gestión | El archivo está abierto en otro programa, como Excel";
                Pulsar(editor, "GuardarBtn");
                Assert.Null(MensajeEsperado);
            }
            Assert.Same(editor, Editor(vista));
            Pulsar(editor, "GuardarBtn");
            Esperar(() => Editor(vista) == null);
            Assert.Contains("Otro", File.ReadAllLines(Resultados)[7]);
        });

        /// <summary>De madrugada, sin empresa en el catálogo, incoherente y con un nombre que no cabe.</summary>
        private void AñadirRaras()
        {
            void G(string empresa, DateTime inicio, DateTime fin, string tiempo, params Pausa[] pausas)
            {
                var gestion = new Gestion
                {
                    Usuario = "prueba", Empresa = new Empresa { Nombre = empresa, NIF = "X1" }, Tipo = new Tipo { Nombre = "Tipo que ya no existe en el catálogo" },
                    FechaInicio = inicio, FechaFin = fin, Pausas = pausas.ToList(), TiempoTotal = tiempo, Comentario = " con espacios "
                };
                var campos = gestion.ALinea().Split('\t');
                campos[1] = File.ReadAllLines(Resultados).Length.ToString();
                File.AppendAllText(Resultados, string.Join('\t', campos) + Environment.NewLine, new UTF8Encoding(false));
            }
            G("Comunidad de propietarios de la avenida de la Constitución número 114", Hoy.AddHours(-2), Hoy.AddHours(5.5).AddSeconds(7), "7:30:07");
            G("Incoherente", Hoy.AddHours(15), Hoy.AddHours(14), "0:20:00");
            G("Pausa fuera", Hoy.AddHours(16), Hoy.AddHours(17), "0:50:00", new Pausa { FechaInicio = Hoy.AddHours(18), FechaFin = Hoy.AddHours(18.5) });
            G("Tarde", Hoy.AddHours(21), Hoy.AddHours(23.9), "2:54:00");
        }

        [Fact]
        public void Gestiones_raras_y_ventana_estrecha() => Probar((ventana, vista) =>
        {
            Assert.Equal(10, Filas(vista).Count);
            Capturar(ventana, "56_seguimiento_raras");
            string[] antes = File.ReadAllLines(Resultados);
            foreach (string empresa in new[] { "Incoherente", "Pausa fuera", "Comunidad de propietarios de la avenida de la Constitución número 114" })
            {
                var editor = Abrir(vista, empresa);
                Assert.False(editor.HayCambios, empresa);
                Assert.Contains(string.Join('\t', editor.Borrador().ALinea()), antes);
                Capturar(ventana, "57_editor_raro_" + empresa[..5]);
            }
            Assert.Equal(antes, File.ReadAllLines(Resultados));

            // Cambiar solo el comentario de una incoherente se puede y no toca sus tiempos.
            var incoherente = Abrir(vista, "Incoherente");
            ((TextBox)incoherente.FindName("ComentarioTB")).Text = "Revisada";
            Pulsar(incoherente, "GuardarBtn");
            Esperar(() => Editor(vista) == null);
            string[] despues = File.ReadAllLines(Resultados);
            int cambiada = Enumerable.Range(0, antes.Length).Single(i => antes[i] != despues[i]);
            Assert.Equal(antes[cambiada].Replace(" con espacios ", "Revisada"), despues[cambiada]);
        }, AñadirRaras);

        [Fact]
        public void El_menu_cambia_de_seccion_con_y_sin_clic() => Probar((ventana, vista) =>
        {
            var header = ((Grid)ventana.Content).Children.OfType<Header>().Single();
            UIElement Actual() => ((Grid)ventana.Content).Children.Cast<UIElement>().Single(x => x is not Header);
            Assert.Same(vista, Actual());

            var gestiones = (RadioButton)header.FindName("GestionesMenuItem");
            gestiones.IsChecked = true;
            var lista = Assert.IsType<ContadorAsesoria.Views.Gestiones.Gestiones>(Actual());
            ventana.MostrarModificarGestion(null);
            Assert.NotSame(lista, Actual());
            gestiones.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Same(lista, Actual());
        });

        [Fact]
        public void Ventana_estrecha() => Probar((ventana, vista) =>
        {
            Capturar(ventana, "58_seguimiento_estrecho");
            Abrir(vista, "Construcciones Peñalver");
            Capturar(ventana, "59_editor_estrecho");
        }, ancho: 700);
    }
}
