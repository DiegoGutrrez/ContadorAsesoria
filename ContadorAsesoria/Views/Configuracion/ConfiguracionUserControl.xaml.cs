using ContadorAsesoria.Windows.Utils;
using ContadorAsesoria.Components;
using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using Newtonsoft.Json;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace ContadorAsesoria.Views.Configuracion
{
    public partial class ConfiguracionUserControl : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>Un día.</summary>
        private const int MaximoMinutosInactividad = 1440;

        private const int MaximoRecientes = 10;

        /// <summary>Evita marcar cambios mientras se cargan los valores en los controles.</summary>
        private bool _cargando = false;

        /// <summary>Cada opción está en la posición del número que se guarda.</summary>
        private readonly RadioButton[] _tamaños;
        private readonly RadioButton[] _posiciones;

        /// <summary>Inicio en dos filas y en tres.</summary>
        private readonly RadioButton[] _filas;

        /// <summary>El texto de error de cada campo, en el orden en que se ven.</summary>
        private readonly Dictionary<TextBox, TextBlock> _errores;

        public ConfiguracionUserControl()
        {
            InitializeComponent();

            _tamaños = tamañosGrid.Children.OfType<RadioButton>().ToArray();
            _posiciones = posicionesGrid.Children.OfType<RadioButton>().ToArray();
            _filas = filasGrid.Children.OfType<RadioButton>().ToArray();
            _errores = new Dictionary<TextBox, TextBlock>
            {
                [resultadosTB] = resultadosError,
                [empresasTB] = empresasError,
                [tiposTB] = tiposError,
                [gestionesRecientesTB] = gestionesRecientesError,
                [inactividadTB] = inactividadError
            };
            versionTB.Text = "Versión " + Actualizador.VersionActual;
            buscarActualizacionBtn.Visibility = Actualizador.Instalado ? Visibility.Visible : Visibility.Collapsed;
            CargarConfiguración();
            MostrarZoom();
        }

        /// <summary>El tamaño de la interfaz se aplica y se guarda al momento, sin pasar por Guardar.</summary>
        public void MostrarZoom()
        {
            zoomText.Text = $"{Zoom.Porcentaje} %";
            reducirBtn.IsEnabled = Zoom.SePuedeReducir;
            aumentarBtn.IsEnabled = Zoom.SePuedeAumentar;
        }

        private void reducirBtn_Click(object sender, RoutedEventArgs e) => Zoom.Reducir();

        private void aumentarBtn_Click(object sender, RoutedEventArgs e) => Zoom.Aumentar();

        private async void buscarActualizacionBtn_Click(object sender, RoutedEventArgs e)
        {
            buscarActualizacionBtn.IsEnabled = false;
            actualizacionText.Text = "Buscando…";
            actualizacionText.Visibility = Visibility.Visible;
            actualizacionText.Text = await Global.mainWindow.AvisoActualizacion.BuscarAsync(pedido: true) switch
            {
                Actualizador.Resultado.AlDia => "Tiene la última versión.",
                Actualizador.Resultado.Descargada => $"Versión {Actualizador.VersionPendiente} lista: pulse Instalar, arriba.",
                _ => "No se ha podido comprobar. Revise la conexión a Internet."
            };
            buscarActualizacionBtn.IsEnabled = true;
        }

        private void CargarConfiguración()
        {
            _cargando = true;
            try
            {
                usuarioTB.Text = Global.GlobalConfiguration.usuario;
                resultadosTB.Text = Global.GlobalConfiguration.ruta_archivo_resultados;
                empresasTB.Text = Global.GlobalConfiguration.ruta_archivo_empresas;
                tiposTB.Text = Global.GlobalConfiguration.ruta_archivo_tipos;
                gestionesRecientesTB.Text = Global.GlobalConfiguration.gestiones_recientes.ToString();
                inactividadTB.Text = Global.GlobalConfiguration.minutos_inactividad.ToString();

                VentanaFlotanteCB.IsChecked = Global.GlobalConfiguration.ventana_flotante;
                Marcar(_tamaños, Global.GlobalConfiguration.tamaño_gestion_en_curso);
                Marcar(_posiciones, Global.GlobalConfiguration.posicion_gestion_en_curso);
                Marcar(_filas, Global.GlobalConfiguration.inicio_en_tres_filas ? 1 : 0);
            }
            finally
            {
                _cargando = false;
            }

            foreach (var campo in _errores.Keys)
                MostrarError(campo, null);

            ActualizarDibujo();
            ActualizarBotones();
        }

        /// <summary>Con un valor fuera de rango en el archivo no queda marcada ninguna.</summary>
        private static void Marcar(RadioButton[] opciones, int valor)
        {
            for (int i = 0; i < opciones.Length; i++)
                opciones[i].IsChecked = i == valor;
        }

        /// <summary>El número de la opción marcada, o -1.</summary>
        private static int Elegida(RadioButton[] opciones) => Array.FindIndex(opciones, o => o.IsChecked == true);

        /// <summary>El título de la posición y el tamaño de la miniatura.</summary>
        private void ActualizarDibujo()
        {
            var (ancho, alto) = Elegida(_tamaños) switch { 0 => (58.0, 26.0), 2 => (112.0, 58.0), _ => (112.0, 26.0) };
            Resources["AnchoMiniatura"] = ancho;
            Resources["AltoMiniatura"] = alto;

            int posicion = Elegida(_posiciones);
            posicionText.Text = posicion < 0 ? "Posición" : "Posición: " + AutomationProperties.GetName(_posiciones[posicion]).ToLower();
        }

        /// <summary>Habilita/deshabilita los botones según si hay cambios sin guardar.</summary>
        private void ActualizarBotones()
        {
            bool hayCambios = HayCambios();
            guardarBtn.IsEnabled = hayCambios;
            restablecerBtn.IsEnabled = hayCambios;
        }

        /// <summary>Compara el estado actual de los controles con la configuración guardada.</summary>
        private bool HayCambios()
        {
            if (usuarioTB.Text != (Global.GlobalConfiguration.usuario ?? "")) return true;
            if (resultadosTB.Text != (Global.GlobalConfiguration.ruta_archivo_resultados ?? "")) return true;
            if (empresasTB.Text != (Global.GlobalConfiguration.ruta_archivo_empresas ?? "")) return true;
            if (tiposTB.Text != (Global.GlobalConfiguration.ruta_archivo_tipos ?? "")) return true;

            if (!int.TryParse(gestionesRecientesTB.Text, out int recientes)
                || recientes != Global.GlobalConfiguration.gestiones_recientes) return true;

            if (!int.TryParse(inactividadTB.Text, out int inactividad)
                || inactividad != Global.GlobalConfiguration.minutos_inactividad) return true;

            if ((Elegida(_filas) == 1) != Global.GlobalConfiguration.inicio_en_tres_filas) return true;

            if ((VentanaFlotanteCB.IsChecked == true) != Global.GlobalConfiguration.ventana_flotante) return true;

            int tamaño = Elegida(_tamaños);
            if (tamaño >= 0 && tamaño != Global.GlobalConfiguration.tamaño_gestion_en_curso) return true;

            int posicion = Elegida(_posiciones);
            if (posicion >= 0 && posicion != Global.GlobalConfiguration.posicion_gestion_en_curso) return true;

            return false;
        }

        private void Campo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_cargando) return;
            MostrarError((TextBox)sender, null);
            ActualizarBotones();
        }

        private void examinarResultadosBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog(resultadosTB.Text);
            if (res != string.Empty)
            {
                resultadosTB.Text = res;
            }
        }

        private void examinarEmpresasBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog(empresasTB.Text);
            if (res != string.Empty)
            {
                empresasTB.Text = res;
            }
        }

        private void examinarTiposBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = AbrirFileDialog(tiposTB.Text);
            if (res != string.Empty)
            {
                tiposTB.Text = res;
            }
        }

        private string AbrirFileDialog(string rutaActual)
        {
            var ofd = new System.Windows.Forms.OpenFileDialog();

            ofd.InitialDirectory = string.IsNullOrWhiteSpace(rutaActual)
                ? Archivos.CarpetaAplicacion
                : Path.GetDirectoryName(Path.GetFullPath(rutaActual));
            // Sin esto el diálogo cambia la carpeta de trabajo y las rutas relativas dejan de valer.
            ofd.RestoreDirectory = true;
            ofd.Filter = "txt files (*.txt)|*.txt|All files (*.*)|*.*";
            ofd.FilterIndex = 2;

            if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                return ofd.FileName;
            }
            else
            {
                return string.Empty;
            }
        }

        private void restablecerBtn_Click(object sender, RoutedEventArgs e)
        {
            // Descarta los cambios y vuelve a los valores guardados
            CargarConfiguración();
        }

        private void guardarBtn_Click(object sender, RoutedEventArgs e)
        {
            SaveConfiguration();
        }

        // ------------------------------------------------------------
        //  Errores
        // ------------------------------------------------------------

        /// <summary>Explica el error debajo del campo y lo marca en rojo. Con null lo quita.</summary>
        private void MostrarError(TextBox campo, string? error)
        {
            if (!_errores.TryGetValue(campo, out var texto))
                return;

            texto.Text = error;
            texto.Visibility = error != null ? Visibility.Visible : Visibility.Collapsed;
            if (error != null)
            {
                campo.BorderBrush = (Brush)FindResource("DangerBrush");
                campo.BorderThickness = new Thickness(2);
            }
            else
            {
                campo.ClearValue(BorderBrushProperty);
                campo.ClearValue(BorderThicknessProperty);
            }
            avisoText.Visibility = HayErrores ? Visibility.Visible : Visibility.Collapsed;
        }

        private bool HayErrores => _errores.Values.Any(t => t.Visibility == Visibility.Visible);

        private int LeerNumero(TextBox campo, int maximo)
        {
            if (int.TryParse(campo.Text, out int numero) && numero >= 0 && numero <= maximo)
                return numero;

            MostrarError(campo, $"Escriba un número entre 0 y {maximo}.");
            return 0;
        }

        /// <summary>
        /// Comprueba las rutas que han cambiado antes de guardarlas. Con un archivo que no vale, el
        /// programa no volvería a abrirse. Lo escrito se queda para poder corregirlo.
        /// </summary>
        private void ComprobarRutas()
        {
            var config = Global.GlobalConfiguration;
            var rutas = new[]
            {
                (Nombre: "resultados", Campo: resultadosTB, Actual: config.ruta_archivo_resultados, Error: (Func<string, string?>)ValidadorArchivos.ErrorResultados),
                (Nombre: "empresas", Campo: empresasTB, Actual: config.ruta_archivo_empresas, Error: ValidadorArchivos.ErrorEmpresas),
                (Nombre: "tipos", Campo: tiposTB, Actual: config.ruta_archivo_tipos, Error: ValidadorArchivos.ErrorTipos)
            };
            var cambiadas = rutas.Where(r => r.Campo.Text != (r.Actual ?? "")).ToList();

            foreach (var ruta in cambiadas)
            {
                try
                {
                    string nueva = ruta.Campo.Text;
                    if (string.IsNullOrWhiteSpace(nueva))
                        MostrarError(ruta.Campo, "Falta la ruta del archivo.");
                    else if (rutas.Any(r => r.Campo != ruta.Campo && !string.IsNullOrWhiteSpace(r.Campo.Text)
                                            && ValidadorArchivos.MismoArchivo(r.Campo.Text, nueva)))
                        MostrarError(ruta.Campo, "No puede ser el mismo que otro de los archivos de datos.");
                    else if (File.Exists(nueva))
                        MostrarError(ruta.Campo, ruta.Error(nueva));
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "ComprobarRutas");
                    MostrarError(ruta.Campo, "No se puede usar este archivo. " + ex.Message);
                }
            }

            // Los archivos nuevos se crean al final: si hay algo que corregir, todavía no se pregunta.
            foreach (var ruta in cambiadas.TakeWhile(_ => !HayErrores).Where(r => !File.Exists(r.Campo.Text)))
            {
                if (Mensaje.Mostrar($"No existe el archivo de {ruta.Nombre}", "¿Crear uno nuevo, vacío, en esta ruta?", ruta: ruta.Campo.Text,
                        error: false, si: "Crear", no: "No crear") != MessageBoxResult.Yes)
                {
                    MostrarError(ruta.Campo, "Este archivo no existe.");
                    continue;
                }

                try
                {
                    Archivos.EscribirLineas(ruta.Campo.Text, ruta.Nombre == "resultados" ? new[] { Gestion.Cabecera } : Array.Empty<string>());
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "ComprobarRutas");
                    MostrarError(ruta.Campo, "No se ha podido crear el archivo. " + ex.Message);
                }
            }
        }

        private void SaveConfiguration()
        {
            foreach (var campo in _errores.Keys)
                MostrarError(campo, null);

            int recientes = LeerNumero(gestionesRecientesTB, MaximoRecientes);
            int minutosInactividad = LeerNumero(inactividadTB, MaximoMinutosInactividad);
            ComprobarRutas();
            if (HayErrores)
            {
                _errores.First(x => x.Value.Visibility == Visibility.Visible).Key.Focus();
                return;
            }

            Global.GlobalConfiguration.usuario = usuarioTB.Text;
            Global.GlobalConfiguration.ruta_archivo_resultados = resultadosTB.Text;
            Global.GlobalConfiguration.ruta_archivo_empresas = empresasTB.Text;
            Global.GlobalConfiguration.ruta_archivo_tipos = tiposTB.Text;
            Global.GlobalConfiguration.gestiones_recientes = recientes;
            Global.GlobalConfiguration.minutos_inactividad = minutosInactividad;
            Global.GlobalConfiguration.inicio_en_tres_filas = Elegida(_filas) == 1;

            Global.GlobalConfiguration.ventana_flotante = VentanaFlotanteCB.IsChecked == true;

            // Sin ninguna marcada (valor fuera de rango en el archivo) se deja como está.
            int tamaño = Elegida(_tamaños);
            if (tamaño >= 0)
                Global.GlobalConfiguration.tamaño_gestion_en_curso = tamaño;

            int posicion = Elegida(_posiciones);
            if (posicion >= 0)
                Global.GlobalConfiguration.posicion_gestion_en_curso = posicion;

            try
            {
                string json = JsonConvert.SerializeObject(Global.GlobalConfiguration);

                File.WriteAllText(Archivos.RutaConfiguracion, json);

                DataStore.Instance.Refresh(force: true);
                MainView.UpdateUIEvent?.Invoke();

                CargarConfiguración();
            }
            catch (Exception ex)
            {
                Logger.Error("SaveConfiguration: " + ex.Message + "\n" + ex.StackTrace);
                Mensaje.Error("No se ha podido guardar la configuración", ex);
            }
        }

        private void Opcion_Cambiada(object sender, RoutedEventArgs e)
        {
            if (_cargando) return;
            ActualizarDibujo();
            ActualizarBotones();
        }
    }
}
