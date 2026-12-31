# ContadorAsesoria

Aplicación de escritorio (WPF, .NET 10) para contar el tiempo dedicado a cada gestión de una asesoría.

## Instalación y actualización

Ejecute en cada equipo `ContadorAsesoria-Instalador.exe`, de la
[última versión publicada](https://github.com/DiegoGutrrez/ContadorAsesoria/releases/latest). No pide permisos de administrador
e incluye .NET. Si el equipo ya tenía el programa copiado a mano, **elija esa misma carpeta** al instalar: se conservan
`appsettings.json` y la carpeta `datos`, que son la configuración y los datos del usuario. Tampoco se borran al desinstalar.

Después se actualiza solo. Al abrirse y cada seis horas busca una versión nueva en GitHub, la descarga y avisa arriba a la
derecha. No instala nada hasta que se pulsa **Instalar**: entonces se cierra, se actualiza y se vuelve a abrir. Con la ✕ se
deja para la próxima vez que se abra el programa. También se puede buscar desde Configuración.

El instalador no está firmado: al descargarlo con el navegador, SmartScreen avisa (*Más información > Ejecutar de todas
formas*). Con Smart App Control activo, Windows puede bloquearlo sin dar opción.

- La versión instalada se ve en Configuración.
- Registro de errores: `%LocalAppData%\ContadorAsesoria\registro.txt`.
- Gestión en curso, para recuperarla tras apagar el equipo, un cuelgue o un apagón: `%LocalAppData%\ContadorAsesoria\en_curso`.
- Gestiones ya exportadas: junto al archivo de resultados, con el mismo nombre terminado en `.exportadas.txt`. Si se mueve uno,
  hay que mover el otro; si se borra, todas vuelven a contar como no exportadas.
- Copia de la versión anterior de cada archivo de datos: mismo nombre terminado en `.bak`.

## Uso

- **Inicio**: empresa, tipo e Iniciar. Intro elige la primera coincidencia y pasa al campo siguiente. Doble clic en una
  gestión reciente rellena los campos con sus datos, sin iniciarla. En Configuración se elige si el comentario, Cobrar e
  Iniciar van al lado de empresa y tipo (dos filas) o debajo (tres filas). Vale también para la pantalla de modificar.
- La ventana se abre en el sitio y con el tamaño que tenía al cerrar el programa. En Inicio y al modificar, si es más
  alta de lo necesario, las listas de empresas y tipos se alargan para ocuparla.
- **Gestiones**: todas, con filtros. Un clic en una la abre para modificarla o eliminarla.
  **Exportar** guarda en Excel (`.xlsx`) o en CSV, o copia, las que cumplen los filtros, o solo las de la página, con todos los datos
  del archivo de resultados: también el usuario, el ID y las pausas. Recuerda lo que ya se ha exportado, también al copiar, y
  la siguiente vez propone solo lo nuevo. Al modificar o eliminar una gestión ya exportada, avisa antes.
- **Seguimiento**: las de cada día sobre una regla horaria. Al pulsar una se modifica ahí mismo.
- **Horario** de una gestión: se arrastran el inicio, el fin y las pausas, o se escriben las horas (`9:30` o `9:30:15`).
  Con las flechas del teclado se mueve un minuto.
- **Tamaño de la interfaz**: Ctrl + y Ctrl −, y Ctrl 0 para volver al 100 %. También en Configuración.

## Desarrollo

Necesita el SDK de .NET 10 (o Visual Studio 2026).

- `.\lanzar-debug.ps1`: abre la aplicación en Debug.
- `.\lanzar-release.ps1`: compila en Release y la abre.

- `.\publicar.ps1 -SoloCompilar`: genera el instalador en `publicado`, sin publicarlo.
- `.\publicar.ps1`: publica una versión para todos los equipos. Antes hay que subir `<Version>` en
  `ContadorAsesoria.csproj` y llevar los cambios a `master`. El repositorio tiene que ser público.

La letra es Hanken Grotesk, incluida en `ContadorAsesoria\Fonts` con su licencia (OFL).

```
dotnet build
dotnet test ContadorAsesoria.UnitTests
```
