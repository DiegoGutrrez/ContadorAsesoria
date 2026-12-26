using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ContadorAsesoria.Model
{
    /// <summary>
    /// Inicio, fin y pausas de una gestión mientras se modifican, arrastrando o escribiendo.
    ///
    /// Trabaja con segundos: lo que no se toca queda exactamente igual, y mover un punto no cambia los
    /// demás. Lo escrito a mano puede quedar incoherente mientras se corrige: lo explica <see cref="Error"/>.
    /// </summary>
    public sealed class TiemposEditables
    {
        private const string FormatoDeHora = "La hora se escribe hh:mm o hh:mm:ss.";
        private static readonly string[] FormatosHora = { "H:mm:ss", "H:mm" };
        private static readonly TimeSpan Minuto = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan UnDia = TimeSpan.FromDays(1);

        /// <summary>El inicio, el fin o uno de los extremos de una pausa.</summary>
        public sealed class Punto
        {
            public DateTime Dia { get; internal set; }

            /// <summary>Null si no está escrita o no se entiende.</summary>
            public TimeSpan? Hora { get; internal set; }

            public DateTime? Valor
            {
                get => Dia + Hora;
                internal set
                {
                    if (value is DateTime fecha)
                        (Dia, Hora) = (fecha.Date, fecha.TimeOfDay);
                    else
                        Hora = null;
                }
            }

            internal Punto(DateTime dia, TimeSpan? hora) => (Dia, Hora) = (dia.Date, hora);

            internal Punto(DateTime valor) : this(valor, valor.TimeOfDay) { }
        }

        public sealed record Descanso(Punto Inicio, Punto Fin);

        private readonly Gestion _gestion;
        private readonly List<Descanso> _pausas;

        public Punto Inicio { get; }
        public Punto Fin { get; }
        public IReadOnlyList<Descanso> Pausas => _pausas;

        /// <summary>Se ha borrado la fecha del calendario. Los puntos conservan la última.</summary>
        public bool FaltaElDia { get; private set; }

        /// <summary>Con <paramref name="diaNueva"/>, la gestión aún no tiene horas y son de ese día.</summary>
        public TiemposEditables(Gestion gestion, DateTime? diaNueva = null)
        {
            _gestion = gestion;
            Inicio = diaNueva is DateTime dia ? new Punto(dia, null) : new Punto(gestion.FechaInicio);
            Fin = diaNueva is DateTime mismoDia ? new Punto(mismoDia, null) : new Punto(gestion.FechaFin);
            _pausas = gestion.Pausas.Select(p => new Descanso(new Punto(p.FechaInicio), new Punto(p.FechaFin))).ToList();
        }

        // ------------------------------------------------------------
        //  Resultado
        // ------------------------------------------------------------

        /// <summary>Por qué no se pueden guardar estos tiempos. Null si están bien.</summary>
        public string? Error => Leer(out _, out _, out _);

        private string? Leer(out DateTime inicio, out DateTime fin, out List<Pausa> pausas)
        {
            inicio = Inicio.Valor ?? default;
            fin = Fin.Valor ?? default;
            pausas = new List<Pausa>();

            if (FaltaElDia)
                return "Falta la fecha de la gestión.";
            if (Inicio.Valor == null)
                return "Falta la hora de inicio o no es correcta. " + FormatoDeHora;
            if (Fin.Valor == null)
                return "Falta la hora de fin o no es correcta. " + FormatoDeHora;

            foreach (var pausa in _pausas)
            {
                if (pausa.Inicio.Valor is not DateTime inicioPausa || pausa.Fin.Valor is not DateTime finPausa)
                    return $"La pausa {_pausas.IndexOf(pausa) + 1} no está completa o tiene una hora incorrecta. {FormatoDeHora}";
                pausas.Add(new Pausa { FechaInicio = inicioPausa, FechaFin = finPausa });
            }

            // Una gestión antigua con tiempos incoherentes se puede modificar si no se tocan.
            if (_gestion.TieneEstosTiempos(inicio, fin, pausas))
                return null;

            pausas = pausas.OrderBy(p => p.FechaInicio).ToList();
            return Gestion.ErrorDeTiempos(inicio, fin, pausas);
        }

        /// <summary>Hay algo distinto de lo guardado, aunque sea incorrecto.</summary>
        public bool HayCambios => Leer(out var inicio, out var fin, out var pausas) != null
            || !_gestion.TieneEstosTiempos(inicio, fin, pausas);

        /// <summary>Tiempo contado que se guardaría. Null mientras haya un error.</summary>
        public string? TiempoTotal
        {
            get
            {
                var prueba = _gestion.CopiarParaEditar();
                return AplicarA(prueba) == null ? prueba.TiempoTotal : null;
            }
        }

        /// <summary>Pasa los tiempos a la gestión. Si hay un error lo devuelve y no cambia nada.</summary>
        public string? AplicarA(Gestion gestion)
        {
            string? error = Leer(out var inicio, out var fin, out var pausas);
            if (error == null)
                gestion.CambiarTiempos(inicio, fin, pausas);
            return error;
        }

        /// <summary>
        /// Inicio, extremos de cada pausa y fin, en orden: los impares empiezan una pausa y los pares la
        /// terminan. Null si falta alguno o no están en orden, y entonces no se puede dibujar la regla.
        /// </summary>
        public IReadOnlyList<Punto>? EnOrden()
        {
            var puntos = new List<Punto> { Inicio };
            foreach (var pausa in _pausas.OrderBy(p => p.Inicio.Valor).ThenBy(p => p.Fin.Valor))
            {
                puntos.Add(pausa.Inicio);
                puntos.Add(pausa.Fin);
            }
            puntos.Add(Fin);

            for (int i = 0; i < puntos.Count; i++)
            {
                if (puntos[i].Valor == null || (i > 0 && puntos[i].Valor < puntos[i - 1].Valor))
                    return null;
            }

            return puntos;
        }

        // ------------------------------------------------------------
        //  Arrastrar
        // ------------------------------------------------------------

        /// <summary>
        /// Lleva un punto a un minuto exacto, sin cruzar los de al lado ni salir de los días de la gestión.
        /// Al volver al minuto en el que estaba (<paramref name="original"/>) recupera sus segundos.
        /// </summary>
        public void Arrastrar(Punto punto, DateTime destino, DateTime original)
        {
            DateTime minuto = EscalaTiempos.Suelo(destino + Minuto / 2, Minuto);
            Llevar(punto, minuto == EscalaTiempos.Suelo(original, Minuto) ? original : minuto);
        }

        /// <summary>Adelanta o atrasa un punto conservando sus segundos.</summary>
        public void MoverMinutos(Punto punto, int minutos)
        {
            if (punto.Valor is DateTime valor)
                Llevar(punto, valor + minutos * Minuto);
        }

        private void Llevar(Punto punto, DateTime destino)
        {
            var puntos = EnOrden()?.ToList();
            if (puntos == null || punto.Valor is not DateTime actual)
                return;

            int i = puntos.IndexOf(punto);
            DateTime minimo = i == 0 ? Inicio.Dia : EscalaTiempos.Suelo(puntos[i - 1].Valor!.Value, Minuto) + Minuto;
            DateTime maximo = (i == puntos.Count - 1 ? Fin.Dia + UnDia : EscalaTiempos.Suelo(puntos[i + 1].Valor!.Value, Minuto)) - Minuto;

            // Dos puntos que ya estaban a menos de un minuto no se separan solos al tocarlos.
            if (minimo > actual) minimo = actual;
            if (maximo < actual) maximo = actual;
            punto.Valor = destino < minimo ? minimo : destino > maximo ? maximo : destino;
        }

        // ------------------------------------------------------------
        //  Escribir
        // ------------------------------------------------------------

        /// <summary>Pone la hora escrita, hh:mm o hh:mm:ss. Devuelve false si no se entiende.</summary>
        public bool Escribir(Punto punto, string texto)
        {
            bool correcta = DateTime.TryParseExact(texto.Trim(), FormatosHora, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime hora);
            punto.Hora = correcta ? hora.TimeOfDay : null;
            if (correcta && punto != Inicio && punto != Fin)
                ElegirDia(punto);
            return correcta;
        }

        /// <summary>
        /// Una pausa solo lleva la hora. Si la gestión pasa de medianoche, su día es el que la deja dentro
        /// de la gestión y con el fin después del inicio; si valen varios, el más cercano al que tenía.
        /// </summary>
        private void ElegirDia(Punto punto)
        {
            if (Fin.Dia == Inicio.Dia)
            {
                punto.Dia = Inicio.Dia;
                return;
            }

            if (Inicio.Valor is not DateTime inicio || Fin.Valor is not DateTime fin || punto.Hora is not TimeSpan hora)
                return;

            var pausa = _pausas.First(p => p.Inicio == punto || p.Fin == punto);
            DateTime minimo = punto == pausa.Fin && pausa.Inicio.Valor is DateTime i && i > inicio ? i : inicio;
            DateTime referencia = punto.Dia + hora;

            DateTime? mejor = null;
            for (DateTime dia = minimo.Date; dia <= fin.Date; dia += UnDia)
            {
                DateTime candidata = dia + hora;
                if (candidata >= minimo && candidata <= fin
                    && (mejor == null || (candidata - referencia).Duration() < (mejor.Value - referencia).Duration()))
                {
                    mejor = candidata;
                }
            }

            if (mejor != null)
                punto.Valor = mejor;
        }

        /// <summary>Lleva la gestión entera a otro día.</summary>
        public void CambiarDia(DateTime? dia)
        {
            FaltaElDia = dia == null;
            if (dia is not DateTime nuevo)
                return;

            TimeSpan salto = nuevo.Date - Inicio.Dia;
            foreach (var punto in _pausas.SelectMany(p => new[] { p.Inicio, p.Fin }).Append(Inicio).Append(Fin))
                punto.Dia += salto;
        }

        /// <summary>Día en el que termina, si no es el mismo en el que empieza.</summary>
        public void CambiarDiaFin(DateTime dia)
        {
            Fin.Dia = dia.Date;
            foreach (var punto in _pausas.SelectMany(p => new[] { p.Inicio, p.Fin }))
            {
                if (punto.Valor < Inicio.Valor || punto.Valor > Fin.Valor)
                    ElegirDia(punto);
            }
        }

        /// <summary>Hace falta indicar el día de fin: no es el de inicio o la hora de fin es anterior.</summary>
        public bool PideDiaFin => Fin.Dia != Inicio.Dia || Fin.Valor < Inicio.Valor;

        // ------------------------------------------------------------
        //  Pausas
        // ------------------------------------------------------------

        /// <summary>
        /// Añade una pausa en medio del tramo más largo. Si no cabe o faltan horas, queda vacía para escribirla.
        /// </summary>
        public Descanso AñadirPausa()
        {
            var puntos = EnOrden();
            int tramo = 0;
            TimeSpan Largo(int i) => puntos![i + 1].Valor!.Value - puntos[i].Valor!.Value;
            for (int i = 0; puntos != null && i < puntos.Count; i += 2)
            {
                if (Largo(i) > Largo(tramo))
                    tramo = i;
            }

            int minutos = puntos == null ? 0 : (int)Math.Min(Largo(tramo).TotalMinutes, int.MaxValue);
            if (minutos < 3)
            {
                var vacia = new Descanso(new Punto(Inicio.Dia, null), new Punto(Inicio.Dia, null));
                _pausas.Add(vacia);
                return vacia;
            }

            int duracion = Math.Clamp(minutos / 3, 1, 10);
            DateTime inicio = EscalaTiempos.Suelo(puntos![tramo].Valor!.Value, Minuto) + (minutos - duracion) / 2 * Minuto;
            var nueva = new Descanso(new Punto(inicio), new Punto(inicio + duracion * Minuto));
            int posicion = _pausas.FindIndex(p => p.Inicio.Valor > inicio);
            _pausas.Insert(posicion < 0 ? _pausas.Count : posicion, nueva);
            return nueva;
        }

        public void QuitarPausa(Descanso pausa) => _pausas.Remove(pausa);
    }
}
