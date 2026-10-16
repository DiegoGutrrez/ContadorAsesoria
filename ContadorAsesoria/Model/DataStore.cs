using System;
using System.Collections.Generic;
using System.IO;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Mantiene en memoria las empresas y tipos y solo vuelve a leerlos
    /// cuando los archivos han cambiado.
    /// </summary>
    public sealed class DataStore
    {
        private readonly object _sync = new();
        private string? _empresasPath;
        private string? _tiposPath;
        private DateTime _empresasLastWriteUtc;
        private DateTime _tiposLastWriteUtc;
        private List<Empresa> _empresas = new();
        private List<Tipo> _tipos = new();

        public static DataStore Instance { get; } = new();

        public static void EnsureFileExists(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
                throw new ArgumentException("La ruta del archivo no puede estar vacía.", nameof(path));

            var fullPath = Path.GetFullPath(path);
            var directory = Path.GetDirectoryName(fullPath);
            if (!String.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            if (!File.Exists(fullPath))
                File.WriteAllText(fullPath, String.Empty);
        }

        public IReadOnlyList<Empresa> Empresas
        {
            get
            {
                EnsureLoaded();
                return _empresas;
            }
        }

        public IReadOnlyList<Tipo> Tipos
        {
            get
            {
                EnsureLoaded();
                return _tipos;
            }
        }

        public void Refresh(bool force = false)
        {
            lock (_sync)
            {
                var empresasPath = Global.GlobalConfiguration.ruta_archivo_empresas;
                var tiposPath = Global.GlobalConfiguration.ruta_archivo_tipos;

                if (force || HasChanged(empresasPath, _empresasPath, _empresasLastWriteUtc))
                {
                    _empresas = File.Exists(empresasPath)
                        ? Empresa.CargarEmpresasDesdeArchivo(empresasPath)
                        : new List<Empresa>();
                    _empresasPath = empresasPath;
                    _empresasLastWriteUtc = GetLastWriteUtc(empresasPath);
                }

                if (force || HasChanged(tiposPath, _tiposPath, _tiposLastWriteUtc))
                {
                    _tipos = File.Exists(tiposPath)
                        ? Tipo.CargarTiposDesdeArchivo(tiposPath)
                        : new List<Tipo>();
                    _tiposPath = tiposPath;
                    _tiposLastWriteUtc = GetLastWriteUtc(tiposPath);
                }

                Global.EmpresasGlobal = new List<Empresa>(_empresas);
                Global.TiposGlobal = new List<Tipo>(_tipos);
            }
        }

        private void EnsureLoaded()
        {
            Refresh();
        }

        private static bool HasChanged(string path, string? cachedPath, DateTime cachedWriteUtc)
        {
            return !String.Equals(path, cachedPath, StringComparison.OrdinalIgnoreCase)
                || GetLastWriteUtc(path) != cachedWriteUtc;
        }

        private static DateTime GetLastWriteUtc(string path)
        {
            return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        }
    }
}
