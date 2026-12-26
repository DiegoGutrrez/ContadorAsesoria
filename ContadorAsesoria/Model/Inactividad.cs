using System;
using System.Runtime.InteropServices;

namespace ContadorAsesoria.Model
{
    /// <summary>Rato con el cronómetro en marcha y el equipo sin usar o suspendido.</summary>
    /// <param name="Contado">Tiempo que llevaba la gestión al dejar de usar el equipo.</param>
    /// <param name="ContadoAlVolver">Tiempo que marcaba el cronómetro al volver a usarlo.</param>
    public sealed record Ausencia(DateTime Desde, DateTime Hasta, TimeSpan Duracion, TimeSpan Contado, TimeSpan ContadoAlVolver);

    /// <summary>
    /// Recuerda cuándo se usó el equipo por última vez. Un salto grande entre dos usos seguidos del
    /// teclado o el ratón es una ausencia, tanto si el equipo estaba encendido como suspendido.
    ///
    /// Se mide con el contador de Windows, que incluye el tiempo suspendido y no cambia con la hora
    /// de verano ni al poner el reloj en hora.
    /// </summary>
    public sealed class Inactividad
    {
        /// <summary>Contador de Windows, en milisegundos: ahora y en el último uso. Se sustituye en las pruebas.</summary>
        public static Func<(uint Ahora, uint UltimoUso)> Contador { get; set; } = LeerContador;

        private readonly TimeSpan _minimo;
        private uint _ultimoUso;

        public DateTime UltimoUso { get; private set; }

        /// <summary>Tiempo que llevaba la gestión en el último uso del equipo.</summary>
        public TimeSpan Contado { get; private set; }

        /// <param name="minimo">Rato sin usar el equipo que se considera una ausencia. Con cero no se vigila.</param>
        public Inactividad(TimeSpan minimo, TimeSpan contado, DateTime ahora)
        {
            _minimo = minimo;
            Reiniciar(contado, ahora);
        }

        private bool EsAusencia(double milisegundos) =>
            _minimo > TimeSpan.Zero && milisegundos >= _minimo.TotalMilliseconds;

        /// <summary>Empieza a vigilar desde ahora.</summary>
        public void Reiniciar(TimeSpan contado, DateTime ahora)
        {
            _ultimoUso = Contador().Ahora;
            UltimoUso = ahora;
            Contado = contado;
        }

        /// <summary>El equipo lleva sin usarse el mínimo, o se ha vuelto y aún no se ha preguntado.</summary>
        public bool SinUsar => EsAusencia(unchecked(Contador().Ahora - _ultimoUso));

        /// <summary>
        /// Devuelve la ausencia si se acaba de volver de una. Se repite hasta llamar a <see cref="Reiniciar"/>.
        /// </summary>
        public Ausencia? Comprobar(TimeSpan contado, DateTime ahora)
        {
            var (contador, uso) = Contador();
            int salto = unchecked((int)(uso - _ultimoUso));
            if (salto <= 0)
                return null;

            TimeSpan desdeElUso = TimeSpan.FromMilliseconds(unchecked(contador - uso));
            if (EsAusencia(salto))
                return new Ausencia(UltimoUso, ahora - desdeElUso, TimeSpan.FromMilliseconds(salto), Contado, contado - desdeElUso);

            _ultimoUso = uso;
            UltimoUso = ahora - desdeElUso;
            Contado = contado - desdeElUso;
            return null;
        }

        private static (uint, uint) LeerContador()
        {
            var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
            bool leido = GetLastInputInfo(ref info);
            uint ahora = GetTickCount();
            return (ahora, leido ? info.dwTime : ahora);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO info);

        [DllImport("kernel32.dll")]
        private static extern uint GetTickCount();
    }
}
