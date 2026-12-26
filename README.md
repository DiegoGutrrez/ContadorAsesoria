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

## Desarrollo

Necesita el SDK de .NET 10 (o Visual Studio 2026).

- `.\lanzar-debug.ps1`: abre la aplicación en Debug.
- `.\lanzar-release.ps1`: compila en Release y la abre.

```
dotnet build
dotnet test ContadorAsesoria.UnitTests
```
