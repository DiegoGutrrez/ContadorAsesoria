using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static ContadorAsesoria.Model.Global;

namespace ContadorAsesoria.Windows.Utils
{
    /// <summary>
    /// Interaction logic for MessageBoxSiNo.xaml
    /// </summary>
    public partial class MessageBoxSiNo : Window
    {
        MessageBoxResult _result = MessageBoxResult.None;

        public MessageBoxSiNo(string message)
        {            
            InitializeComponent();

            MensajeTB.Text = message;
            //CalculatePosition();
        }

        public MessageBoxResult CustomShowDialog()
        {
            Task.Run(() =>
            {
                Thread.Sleep(1);
                Dispatcher.BeginInvoke(new Action(() => { CalculatePosition(); }));
            });

            
            this.ShowDialog();
            Icon = null;


            return _result;
        }

        public void SetOwner(Window owner)
        {
            this.Owner = owner;
        }

        public void CalculatePosition()
        {
            //Centra la ventana secundaria en relación con la ventana principal
            double left = this.Owner.Left + (this.Owner.Width - Width) / 2;
            double top = this.Owner.Top + (this.Owner.Height - Height) / 2;
            Left = left;
            Top = top;
        }


        private void SiBtn_Click(object sender, RoutedEventArgs e)
        {
            _result = MessageBoxResult.Yes;

            this.Close();
        }

        private void NoBtn_Click(object sender, RoutedEventArgs e)
        {
            _result = MessageBoxResult.No;

            this.Close();
        }


    }
}
