using ContadorAsesoria.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ContadorAsesoria.Views.Seguimiento
{
    /// <summary>Modifica o elimina una gestión sin salir de Seguimiento. Se despliega debajo de su fila.</summary>
    public partial class EditorGestion : UserControl
    {
        private readonly Gestion _gestion;

        /// <summary>Ha cambiado algún dato: <see cref="Borrador"/> es distinto.</summary>
        public event EventHandler? Cambiado;

        /// <summary>Se ha guardado, eliminado o cancelado. True si ha cambiado el archivo.</summary>
        public event EventHandler<bool>? Terminado;

        public EditorGestion(Gestion gestion)
        {
            _gestion = gestion;
            InitializeComponent();

            EmpresaCB.ItemsSource = ConLaDeLaGestion(DataStore.Instance.Empresas, gestion.Empresa);
            TipoCB.ItemsSource = ConLaDeLaGestion(DataStore.Instance.Tipos, gestion.Tipo);
            EmpresaCB.SelectedItem = gestion.Empresa;
            TipoCB.SelectedItem = gestion.Tipo;
            ComentarioTB.Text = gestion.Comentario;
            CobrarCB.IsChecked = gestion.Cobrar;
            Regla.Cargar(gestion);
            Actualizar();

            // Después de poner los datos, para que solo avisen de lo que cambia el usuario.
            EmpresaCB.SelectionChanged += (_, _) => Actualizar();
            TipoCB.SelectionChanged += (_, _) => Actualizar();
            ComentarioTB.TextChanged += (_, _) => Actualizar();
            Regla.Cambiado += (_, _) => Actualizar();
            CobrarCB.Click += (_, _) =>
            {
                Regla.Cobrar = CobrarCB.IsChecked == true;
                Actualizar();
            };
        }

        /// <summary>
        /// El catálogo con la empresa o el tipo de la gestión en el sitio del suyo. Así, sin elegir otro se
        /// guarda lo que ya había, aunque en Datos se haya cambiado el NIF o ya no exista.
        /// </summary>
        private static List<T> ConLaDeLaGestion<T>(IReadOnlyList<T> catalogo, T suyo) where T : ICatalogo
        {
            var lista = catalogo.ToList();
            int posicion = lista.FindIndex(x => string.Equals(x.Nombre, suyo.Nombre, StringComparison.OrdinalIgnoreCase));
            if (posicion >= 0)
                lista[posicion] = suyo;
            else
                lista.Insert(0, suyo);
            return lista;
        }

        /// <summary>La gestión con los cambios. Si las horas no son correctas, con las que tenía.</summary>
        public Gestion Borrador()
        {
            var copia = _gestion.CopiarParaEditar();
            copia.Empresa = (Empresa)EmpresaCB.SelectedItem;
            copia.Tipo = (Tipo)TipoCB.SelectedItem;
            copia.Cobrar = CobrarCB.IsChecked == true;
            if (ComentarioTB.Text != _gestion.Comentario)
                copia.Comentario = ComentarioTB.Text.Trim();
            Regla.Tiempos.AplicarA(copia);
            return copia;
        }

        public bool HayCambios => EmpresaCB.SelectedItem != _gestion.Empresa || TipoCB.SelectedItem != _gestion.Tipo
            || ComentarioTB.Text != _gestion.Comentario || CobrarCB.IsChecked != _gestion.Cobrar || Regla.Tiempos.HayCambios;

        /// <summary>Al intentar abrir otra gestión u otro día sin haber guardado.</summary>
        public void AvisarDeCambios()
        {
            AvisoText.Visibility = Visibility.Visible;
            AvisoText.BringIntoView();
        }

        private void Actualizar()
        {
            TotalRun.Text = Regla.Total;
            GuardarBtn.IsEnabled = HayCambios && Regla.Tiempos.Error == null;
            if (!HayCambios)
                AvisoText.Visibility = Visibility.Collapsed;
            Cambiado?.Invoke(this, EventArgs.Empty);
        }

        private void GuardarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivoResultados.Intentar("guardar", Borrador().GuardarCambios))
                Terminado?.Invoke(this, true);
        }

        private void CancelarBtn_Click(object sender, RoutedEventArgs e) => Terminado?.Invoke(this, false);

        private void EliminarBtn_Click(object sender, RoutedEventArgs e) => PedirConfirmacion(true);

        private void NoEliminarBtn_Click(object sender, RoutedEventArgs e) => PedirConfirmacion(false);

        private void PedirConfirmacion(bool pedir)
        {
            EliminarBtn.Visibility = pedir ? Visibility.Collapsed : Visibility.Visible;
            ConfirmarPanel.Visibility = pedir ? Visibility.Visible : Visibility.Collapsed;
            (pedir ? NoEliminarBtn : EliminarBtn).Focus();
        }

        private void SiEliminarBtn_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivoResultados.Intentar("eliminar", _gestion.Eliminar))
                Terminado?.Invoke(this, true);
        }
    }
}
