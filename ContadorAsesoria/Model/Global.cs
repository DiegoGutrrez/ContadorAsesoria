using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ContadorAsesoria.Model
{
    public class Global
    {
        public static Configuration.Configuration? GlobalConfiguration {  get; set; } = new Configuration.Configuration();

        public static List<Empresa> EmpresasGlobal { get; set; } = new List<Empresa>(); 
    }
}
