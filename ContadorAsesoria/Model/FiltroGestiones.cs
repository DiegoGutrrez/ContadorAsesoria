using System;
using System.Collections.Generic;
using System.Globalization;

namespace ContadorAsesoria.Model
{
    /// <summary>Condiciones de la pantalla Gestiones. Lo que queda vacío no filtra.</summary>
    public sealed record FiltroGestiones
    {
        private static readonly CompareInfo Comparador = CultureInfo.GetCultureInfo("es-ES").CompareInfo;

        /// <summary>Parte del nombre o del NIF, sin distinguir mayúsculas ni acentos.</summary>
        public string Empresa { get; init; } = string.Empty;
        public string? Tipo { get; init; }

        /// <summary>Primer y último día, ambos incluidos. Se compara con el inicio de la gestión.</summary>
        public DateTime? Desde { get; init; }
        public DateTime? Hasta { get; init; }
        public bool? Cobrar { get; init; }

        public bool EstaVacio => this == new FiltroGestiones();

        /// <summary>"empresa «Olivos», tipo Nóminas, del 01/12/2026 al 31/12/2026, cobrables". Vacío si no filtra.</summary>
        public string Descripcion
        {
            get
            {
                static string Fecha(DateTime? dia) => dia!.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                var partes = new List<string>();
                if (Empresa.Length > 0)
                    partes.Add($"empresa «{Empresa}»");
                if (Tipo != null)
                    partes.Add($"tipo {Tipo}");
                if (Desde != null || Hasta != null)
                {
                    partes.Add(Hasta == null ? $"desde el {Fecha(Desde)}"
                        : Desde == null ? $"hasta el {Fecha(Hasta)}"
                        : Desde == Hasta ? $"el {Fecha(Desde)}"
                        : $"del {Fecha(Desde)} al {Fecha(Hasta)}");
                }
                if (Cobrar != null)
                    partes.Add(Cobrar.Value ? "cobrables" : "no cobrables");
                return string.Join(", ", partes);
            }
        }

        public bool Cumple(Gestion g) =>
            (Empresa.Length == 0 || Contiene(g.Empresa.Nombre) || Contiene(g.Empresa.NIF))
            && (Tipo == null || g.Tipo.Nombre == Tipo)
            && (Desde == null || g.FechaInicio.Date >= Desde)
            && (Hasta == null || g.FechaInicio.Date <= Hasta)
            && (Cobrar == null || g.Cobrar == Cobrar);

        private bool Contiene(string? texto) =>
            texto != null && Comparador.IndexOf(texto, Empresa, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
