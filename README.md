# ContadorAsesoria

Aplicación de escritorio (WPF, .NET 8) para contar el tiempo dedicado a cada gestión de una asesoría.

## Instalación y actualización

No hay instalador. Compile en **Release** y copie el contenido de la carpeta compilada al equipo. Para actualizar,
cierre el programa y pegue los archivos nuevos encima, sin copiar `appsettings.json` ni la carpeta `datos` si las hubiera:
son la configuración y los datos del usuario.

- La versión instalada se ve en Configuración. Se cambia en `<Version>` de `ContadorAsesoria.csproj`.
- Registro de errores: `%LocalAppData%\ContadorAsesoria\registro.txt`.
- Copia de la versión anterior de cada archivo de datos: mismo nombre terminado en `.bak`.

## Desarrollo

```
dotnet build
dotnet test ContadorAsesoria.UnitTests
```
