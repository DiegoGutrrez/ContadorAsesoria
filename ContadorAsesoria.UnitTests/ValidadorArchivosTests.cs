using ContadorAsesoria.Model;
using System;
using System.IO;
using Xunit;

namespace ContadorAsesoria.UnitTests
{
    public sealed class ValidadorArchivosTests : IDisposable
    {
        private const string Linea = "ana\t1\tUno SL\tB1\tFiscal\tSI\t03-02-2025 09:00:00\t03-02-2025 10:00:00\t01:00:00\tnota";

        private readonly string _ruta = Path.GetTempFileName();

        public void Dispose() => File.Delete(_ruta);

        private string Escribir(string texto)
        {
            File.WriteAllText(_ruta, texto);
            return _ruta;
        }

        [Fact]
        public void Archivos_validos()
        {
            Assert.Null(ValidadorArchivos.ErrorEmpresas(Escribir("U\tUno SL\tB1\r\n\r\nD\tDos SL\tB2\r\n")));
            Assert.Null(ValidadorArchivos.ErrorTipos(Escribir("F\tFiscal\r\n")));
            Assert.Null(ValidadorArchivos.ErrorResultados(Escribir(Gestion.Cabecera + "\r\nlínea rota\r\n")));
            Assert.Null(ValidadorArchivos.ErrorResultados(Escribir(Gestion.Cabecera + Linea)));  // versión antigua
            Assert.Null(ValidadorArchivos.ErrorResultados(Escribir("otra cabecera\r\n" + Linea)));
        }

        [Fact]
        public void Un_archivo_vacio_vale()
        {
            Escribir("");
            Assert.Null(ValidadorArchivos.ErrorEmpresas(_ruta));
            Assert.Null(ValidadorArchivos.ErrorTipos(_ruta));
            Assert.Null(ValidadorArchivos.ErrorResultados(_ruta));
        }

        [Fact]
        public void El_error_dice_la_linea_del_archivo_contando_las_vacias()
        {
            Assert.Contains("línea 3 del archivo de empresas no tiene 3 campos", ValidadorArchivos.ErrorEmpresas(Escribir("U\tUno SL\tB1\r\n\r\nD\tDos SL\r\n")));
            Assert.Contains("línea 1 del archivo de tipos hay un campo vacío", ValidadorArchivos.ErrorTipos(Escribir("F\t \r\n")));
        }

        [Fact]
        public void Un_archivo_de_otra_cosa_no_vale()
        {
            Escribir("U\tUno SL\tB1\r\n");
            Assert.NotNull(ValidadorArchivos.ErrorTipos(_ruta));
            Assert.NotNull(ValidadorArchivos.ErrorResultados(_ruta));
        }
    }
}
