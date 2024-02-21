using ContadorAsesoria.Model;
using ContadorAsesoria.Views;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ContadorAsesoria.Windows.Opciones
{
    /// <summary>
    /// Lógica de interacción para AñadirEmpresa.xaml
    /// </summary>
    public partial class AñadirEmpresa : Window
    {
        public AñadirEmpresa()
        {
            InitializeComponent();

            
        }

        public void SetOwner(Window owner)
        {
            Owner = owner;

            // Centra la ventana secundaria en relación con la ventana principal
            double left = Owner.Left + (this.Owner.Width - Width) / 2;
            double top = Owner.Top + (Owner.Height - Height) / 2;
            Left = left;
            Top = top;
        }

        private void AñadirBtn_Click(object sender, RoutedEventArgs e)
        {
            if (abreviaturaTB.Text == "" || nombreTB.Text == "" || nifTB.Text == "")
                return;

            Empresa em = new Empresa();
            em.Abreviatura = abreviaturaTB.Text.ToUpper();
            em.Nombre = nombreTB.Text;
            em.NIF = nifTB.Text;

            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            if (em.GuardarEnArchivo(Global.GlobalConfiguration.ruta_archivo_empresas))
            {
                stopwatch.Stop();
                var elapsed = stopwatch.ElapsedMilliseconds;

                Debug.WriteLine(elapsed.ToString());

                MainView.UpdateUIEvent?.Invoke();
                //this.Close();

                LimpiarUI();
            }
        }

        private void LimpiarUI()
        {
            abreviaturaTB.Text = "";
            nombreTB.Text = "";
            nifTB.Text = "";
        }
    }
}
