using ContadorAsesoria.Model;
using System;
using System.Windows;

namespace ContadorAsesoria.Windows
{
    /// <summary>
    /// Pregunta qué hacer con el tiempo contado mientras no se usaba el equipo. Cerrar la ventana
    /// sin elegir lo cuenta, que es lo que ya marcaba el cronómetro.
    /// </summary>
    public partial class AvisoAusencia : Window
    {
        public enum Opcion { Contar, Descontar, Finalizar }

        public Opcion Decision { get; private set; } = Opcion.Contar;

        public AvisoAusencia(Gestion gestion, Ausencia ausencia)
        {
            InitializeComponent();

            string formato = ausencia.Desde.Date == ausencia.Hasta.Date ? "HH:mm" : "dd/MM 'a las' HH:mm";
            string horaDesde = ausencia.Desde.ToString("HH:mm");
            EmpresaText.Text = gestion.Empresa.Nombre;
            FechasText.Text = $"Sin usar desde: {ausencia.Desde.ToString(formato)}. Hasta: {ausencia.Hasta.ToString(formato)}.";
            TiempoText.Text = Gestion.FormatearTiempo(ausencia.Duracion);
            ExplicacionText.Text =
                "No contarlo: queda como una pausa y la gestión sigue.\n" +
                "Contarlo: la gestión sigue con ese tiempo incluido.\n" +
                $"Finalizar: la guarda terminada a las {horaDesde}, con {Gestion.FormatearTiempo(ausencia.Contado)} contados.";
        }

        private void Descontar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Descontar);

        private void Contar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Contar);

        private void Finalizar_Click(object sender, RoutedEventArgs e) => Elegir(Opcion.Finalizar);

        private void Elegir(Opcion opcion)
        {
            Decision = opcion;
            Close();
        }
    }
}
