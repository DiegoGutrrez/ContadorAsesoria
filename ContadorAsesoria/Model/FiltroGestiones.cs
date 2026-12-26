using System;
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
