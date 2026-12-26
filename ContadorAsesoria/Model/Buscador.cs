using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ContadorAsesoria.Model
{
    /// <summary>Lo que se elige de una lista escribiendo su abreviatura o su nombre: empresas y tipos.</summary>
    public interface ICatalogo
    {
        string Abreviatura { get; }
        string Nombre { get; }
    }

    /// <summary>Búsqueda de empresas y tipos, sin distinguir mayúsculas ni tildes.</summary>
    public static class Buscador
    {
        /// <summary>
        /// Los que contienen el texto. Primero el que tiene esa abreviatura exacta, después los que
        /// tienen una palabra que empieza por el texto y al final el resto, sin cambiar su orden.
        /// </summary>
        public static List<T> Filtrar<T>(IEnumerable<T> todos, string texto) where T : ICatalogo
        {
            string buscado = Normalizar(texto.Trim(), out _);
            if (buscado.Length == 0)
                return todos.ToList();

            return todos
                .Select(x => (Elemento: x, Orden: Orden(x, buscado)))
                .Where(x => x.Orden >= 0)
                .OrderBy(x => x.Orden)
                .Select(x => x.Elemento)
                .ToList();
        }

        private static int Orden(ICatalogo x, string buscado)
        {
            string abreviatura = Normalizar(x.Abreviatura, out _);
            if (abreviatura == buscado)
                return 0;

            string todo = abreviatura + " " + Normalizar(x.Nombre, out _);
            int posicion = PrimeraPosicion(todo, buscado);
            return posicion < 0 ? -1 : EmpiezaPalabra(todo, posicion) ? 1 : 2;
        }

        /// <summary>Letras del nombre que coinciden con el texto, para resaltarlas. Null si no hay ninguna.</summary>
        public static (int Inicio, int Longitud)? Coincidencia(string? nombre, string? texto)
        {
            string buscado = Normalizar(texto?.Trim(), out _);
            if (buscado.Length == 0)
                return null;

            string normalizado = Normalizar(nombre, out var origen);
            int posicion = PrimeraPosicion(normalizado, buscado);
            if (posicion < 0)
                return null;

            int inicio = origen[posicion];
            return (inicio, origen[posicion + buscado.Length] - inicio);
        }

        /// <summary>La primera al empezar una palabra y, si no hay, la primera en cualquier sitio.</summary>
        private static int PrimeraPosicion(string texto, string buscado)
        {
            int primera = texto.IndexOf(buscado, StringComparison.Ordinal);
            for (int i = primera; i >= 0; i = i + 1 < texto.Length ? texto.IndexOf(buscado, i + 1, StringComparison.Ordinal) : -1)
            {
                if (EmpiezaPalabra(texto, i))
                    return i;
            }

            return primera;
        }

        private static bool EmpiezaPalabra(string texto, int posicion) =>
            posicion == 0 || !char.IsLetterOrDigit(texto[posicion - 1]);

        /// <summary>
        /// En minúsculas y sin tildes. <paramref name="origen"/> dice de qué letra del texto original sale
        /// cada una, con una posición más para el final.
        /// </summary>
        private static string Normalizar(string? texto, out List<int> origen)
        {
            texto ??= string.Empty;
            origen = new List<int>(texto.Length + 1);
            var resultado = new StringBuilder(texto.Length);
            for (int i = 0; i < texto.Length; i++)
            {
                // Los emojis ocupan dos posiciones que no se pueden normalizar por separado.
                string letra = char.IsSurrogate(texto[i]) ? texto[i].ToString() : texto[i].ToString().Normalize(NormalizationForm.FormD);
                foreach (char c in letra)
                {
                    if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                        continue;
                    resultado.Append(char.ToLowerInvariant(c));
                    origen.Add(i);
                }
            }

            origen.Add(texto.Length);
            return resultado.ToString();
        }
    }
}
