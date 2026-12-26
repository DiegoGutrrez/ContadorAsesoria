using ContadorAsesoria.Windows.Utils;
using ContadorAsesoria.Model;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace ContadorAsesoria.Views.Datos
{
    /// <summary>
    /// Alta, edición y borrado de empresas y tipos: la lista a un lado y la ficha de lo elegido al otro.
    /// Las dos pestañas usan los mismos controles.
    /// </summary>
    public partial class DatosView : UserControl
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>Lo que se cargó en la ficha; null al dar de alta.</summary>
        private ICatalogo? _enFicha;

        /// <summary>Al recargar, la lista avisa de que lo elegido es otro objeto aunque no haya cambiado.</summary>
        private bool _recargando;

        public DatosView()
        {
            InitializeComponent();

            IsVisibleChanged += (_, e) =>
            {
                if (e.NewValue is true)
                    Recargar();
            };
            empresasRB.IsChecked = true;
        }

        private bool DeEmpresas => empresasRB.IsChecked == true;

        private IEnumerable<ICatalogo> Catalogo =>
            DeEmpresas ? (IEnumerable<ICatalogo>)DataStore.Instance.Empresas : DataStore.Instance.Tipos;

        // ============================================================
        //  Lista
        // ============================================================

        private void Pestaña_Checked(object sender, RoutedEventArgs e)
        {
            lista.Elegido = null;
            buscarTB.Clear();
            lista.MostrarNif = DeEmpresas;
            nifPanel.Visibility = DeEmpresas ? Visibility.Visible : Visibility.Collapsed;
            AutomationProperties.SetName(lista, DeEmpresas ? "Empresas" : "Tipos");
            ActualizarTextoVacio();
            MostrarFicha(null);
            Recargar();
        }

        /// <summary>Lo escrito en la ficha solo se pierde si lo elegido ha cambiado en el archivo.</summary>
        private void Recargar()
        {
            try
            {
                _recargando = true;
                lista.Cargar(Catalogo);
                _recargando = false;

                if (Iguales(lista.Elegido, _enFicha))
                    _enFicha = lista.Elegido;
                else
                    MostrarFicha(lista.Elegido);
                Confirmar(false);
            }
            catch (Exception ex)
            {
                _recargando = false;
                Logger.Error(ex, "Recargar");
            }
        }

        private void BuscarTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            lista.Buscar(buscarTB.Text, conservar: true);
            ActualizarTextoVacio();
        }

        private void ActualizarTextoVacio() =>
            lista.TextoVacio = !string.IsNullOrWhiteSpace(buscarTB.Text) ? "No hay nada con ese nombre."
                : DeEmpresas ? "Todavía no hay empresas." : "Todavía no hay tipos.";

        private void Lista_ElegidoCambiado(object? sender, EventArgs e)
        {
            if (!_recargando)
                MostrarFicha(lista.Elegido);
        }

        private void Barra_SizeChanged(object sender, SizeChangedEventArgs e) => AjustarAltoLista();

        private void PageScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e) => AjustarAltoLista();

        /// <summary>La lista llega hasta abajo de la ventana, sin bajar de un mínimo.</summary>
        private void AjustarAltoLista()
        {
            double arriba = contenido.Margin.Top + lista.TranslatePoint(default, contenido).Y;
            lista.Height = Math.Max(300, PageScrollViewer.ViewportHeight - arriba - contenido.Margin.Bottom);
        }

        // ============================================================
        //  Ficha
        // ============================================================

        private void MostrarFicha(ICatalogo? elegido)
        {
            _enFicha = elegido;
            abrevTB.Text = elegido?.Abreviatura ?? string.Empty;
            nombreTB.Text = elegido?.Nombre ?? string.Empty;
            nifTB.Text = (elegido as Empresa)?.NIF ?? string.Empty;
            avisoText.Text = string.Empty;
            Confirmar(false);
            ActualizarFicha();
        }

        /// <summary>
        /// "Añadir" pide todos los campos rellenos; "Guardar cambios", haber modificado alguno.
        /// </summary>
        private void ActualizarFicha()
        {
            bool hay = _enFicha != null;
            tituloText.Text = _enFicha?.Nombre ?? (DeEmpresas ? "Empresa nueva" : "Tipo nuevo");
            nuevaBtn.Content = DeEmpresas ? "Nueva" : "Nuevo";
            nuevaBtn.Visibility = editarPanel.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
            anadirBtn.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;

            anadirBtn.IsEnabled = !hay
                && !string.IsNullOrWhiteSpace(abrevTB.Text)
                && !string.IsNullOrWhiteSpace(nombreTB.Text)
                && (!DeEmpresas || !string.IsNullOrWhiteSpace(nifTB.Text));
            guardarBtn.IsEnabled = hay
                && (abrevTB.Text.Trim().ToUpper() != _enFicha!.Abreviatura
                    || nombreTB.Text.Trim() != _enFicha.Nombre
                    || (_enFicha is Empresa empresa && nifTB.Text.Trim() != empresa.NIF));
            eliminarBtn.IsEnabled = hay;
        }

        /// <summary>Cambia "Eliminar" por la pregunta, en el mismo sitio.</summary>
        private void Confirmar(bool preguntar)
        {
            eliminarBtn.Visibility = preguntar ? Visibility.Collapsed : Visibility.Visible;
            confirmarPanel.Visibility = preguntar ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Campo_TextChanged(object sender, TextChangedEventArgs e)
        {
            avisoText.Text = string.Empty;
            ActualizarFicha();
        }

        private void NuevaBtn_Click(object sender, RoutedEventArgs e)
        {
            lista.Elegido = null;
            abrevTB.Focus();
        }

        private void GuardarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_enFicha != null)
                Guardar();
        }

        private void AnadirBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_enFicha == null)
                Guardar();
        }

        private void EliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            Confirmar(true);
            noEliminarBtn.Focus();
        }

        private void NoEliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            Confirmar(false);
            eliminarBtn.Focus();
        }

        // ============================================================
        //  Cambios en los archivos
        //  Se trabaja sobre copias: si falla la escritura, en memoria no cambia nada.
        // ============================================================

        private void Guardar()
        {
            try
            {
                string abreviatura = Archivos.LimpiarCampo(abrevTB.Text).Trim();
                string nombre = Archivos.LimpiarCampo(nombreTB.Text).Trim();
                string nif = Archivos.LimpiarCampo(nifTB.Text).Trim();

                if (abreviatura.Length == 0 || nombre.Length == 0 || (DeEmpresas && nif.Length == 0))
                {
                    avisoText.Text = DeEmpresas ? "Rellene la abreviatura, el nombre y el NIF." : "Rellene la abreviatura y el nombre.";
                    return;
                }

                var entradas = Catalogo.ToList();
                foreach (var otra in entradas.Where(x => !EsLaDeLaFicha(x)))
                {
                    string? repetido =
                        Mismo(otra.Abreviatura, abreviatura) ? "La abreviatura está repetida."
                        : Mismo(otra.Nombre, nombre) ? "El nombre está repetido."
                        : otra is Empresa empresa && Mismo(empresa.NIF, nif) ? "El NIF está repetido."
                        : null;
                    if (repetido != null)
                    {
                        avisoText.Text = repetido;
                        return;
                    }
                }

                ICatalogo nueva = DeEmpresas
                    ? new Empresa { Abreviatura = abreviatura.ToUpper(), Nombre = nombre, NIF = nif }
                    : new Tipo { Abreviatura = abreviatura.ToUpper(), Nombre = nombre };

                bool alta = _enFicha == null;
                if (alta)
                    entradas.Add(nueva);
                else if (entradas.FindIndex(EsLaDeLaFicha) is int i and >= 0)
                    entradas[i] = nueva;

                // Las empresas se guardan ordenadas por nombre; los tipos, como estén.
                if (!Escribir("guardar", DeEmpresas ? entradas.OrderBy(x => x.Nombre) : entradas))
                    return;

                RefrescarDatos();
                if (alta)
                    buscarTB.Clear();
                lista.Elegido = lista.PorNombre(nombre);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Guardar");
                Mensaje.Error($"No se ha podido guardar {Articulo}", ex);
            }
        }

        private void SiEliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_enFicha == null)
                    return;

                if (Escribir("eliminar", Catalogo.Where(x => !EsLaDeLaFicha(x))))
                    RefrescarDatos();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Eliminar");
                Mensaje.Error($"No se ha podido eliminar {Articulo}", ex);
            }
        }

        private string Articulo => DeEmpresas ? "la empresa" : "el tipo";

        /// <summary>False si no se ha podido: la ficha se queda como estaba para volver a intentarlo.</summary>
        private bool Escribir(string accion, IEnumerable<ICatalogo> entradas) =>
            Mensaje.Intentar($"No se ha podido {accion} {Articulo}", () =>
            {
                if (DeEmpresas)
                    Empresa.GuardarEnArchivo(entradas.Cast<Empresa>().ToList(), Global.GlobalConfiguration.ruta_archivo_empresas);
                else
                    Tipo.GuardarEnArchivo(entradas.Cast<Tipo>().ToList(), Global.GlobalConfiguration.ruta_archivo_tipos);
            });

        private void RefrescarDatos()
        {
            DataStore.Instance.Refresh(force: true);
            MainView.UpdateUIEvent?.Invoke();
            Recargar();
        }

        private bool EsLaDeLaFicha(ICatalogo entrada) => _enFicha != null && Mismo(entrada.Abreviatura, _enFicha.Abreviatura);

        private static bool Mismo(string una, string otra) => string.Equals(una, otra, StringComparison.OrdinalIgnoreCase);

        private static bool Iguales(ICatalogo? una, ICatalogo? otra) =>
            una?.Abreviatura == otra?.Abreviatura && una?.Nombre == otra?.Nombre && (una as Empresa)?.NIF == (otra as Empresa)?.NIF;
    }
}
