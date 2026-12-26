# ContadorAsesoria

Aplicación de escritorio (WPF, .NET 10) para contar el tiempo dedicado a cada gestión de una asesoría.

## Instalación y actualización

No hay instalador. Compile en **Release** y copie al equipo el contenido de
`ContadorAsesoria\bin\Release\net10.0-windows10.0.17763.0`. Incluye .NET, así que no hay que instalar nada más. Para actualizar,
cierre el programa y pegue los archivos nuevos encima, sin copiar `appsettings.json` ni la carpeta `datos` si las hubiera:
son la configuración y los datos del usuario.

- La versión instalada se ve en Configuración. Se cambia en `<Version>` de `ContadorAsesoria.csproj`.
- Registro de errores: `%LocalAppData%\ContadorAsesoria\registro.txt`.
- Gestión en curso, para recuperarla tras apagar el equipo, un cuelgue o un apagón: `%LocalAppData%\ContadorAsesoria\en_curso`.
- Copia de la versión anterior de cada archivo de datos: mismo nombre terminado en `.bak`.

## Uso

- **Inicio**: empresa, tipo e Iniciar. Intro elige la primera coincidencia y pasa al campo siguiente. Doble clic en una
  gestión reciente rellena los campos con sus datos, sin iniciarla.
- **Gestiones**: todas, con filtros. Un clic en una la abre para modificarla o eliminarla.
- **Seguimiento**: las de cada día sobre una regla horaria. Al pulsar una se modifica ahí mismo.
- **Horario** de una gestión: se arrastran el inicio, el fin y las pausas, o se escriben las horas (`9:30` o `9:30:15`).
  Con las flechas del teclado se mueve un minuto.
- **Tamaño de la interfaz**: Ctrl + y Ctrl −, y Ctrl 0 para volver al 100 %. También en Configuración.

## Desarrollo

Necesita el SDK de .NET 10 (o Visual Studio 2026).

- `.\lanzar-debug.ps1`: abre la aplicación en Debug.
- `.\lanzar-release.ps1`: compila en Release y la abre.

La letra es Hanken Grotesk, incluida en `ContadorAsesoria\Fonts` con su licencia (OFL).

```
dotnet build
dotnet test ContadorAsesoria.UnitTests
```
