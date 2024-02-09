using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ContadorAsesoria.Model
{
    public class Global
    {
        public static Configuration.Configuration GlobalConfiguration {  get; set; } = new Configuration.Configuration();

        public static MainWindow mainWindow { get; set; }
        
        public static List<Empresa> EmpresasGlobal { get; set; } = new List<Empresa>();
        public static List<Tipo> TiposGlobal { get; set; } = new List<Tipo>();



        public delegate void EmptyHandler();

        public delegate void MessageBoxResultHandler(MessageBoxResult result);
    }
}
