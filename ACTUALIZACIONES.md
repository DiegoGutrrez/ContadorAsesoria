# Actualización automática

Rama de trabajo. `master` no lleva nada de esto y se sigue distribuyendo copiando la carpeta compilada.

## Cómo funciona

1. Al arrancar y cada 6 horas, la aplicación consulta la última release pública de este repositorio.
2. Si es más nueva, descarga `ContadorAsesoria.exe` en `%LocalAppData%\ContadorAsesoria\actualizaciones` y
   comprueba su SHA-256 con el que publica GitHub.
3. Al reiniciar o cerrar, el ejecutable nuevo espera a que termine el antiguo, lo sustituye y deja el anterior
   como `ContadorAsesoria.exe.anterior`. La configuración y los datos no se tocan.

Si Windows no deja ejecutar el nuevo, el instalado no cambia. No hay instalador.

| Archivo | Qué hace |
|---|---|
| `ContadorAsesoria/Services/Actualizador.cs` | Consulta, descarga, comprobación y sustitución |
| `ContadorAsesoria/App.xaml.cs` | Modo `--aplicar-actualizacion` e instalación al cerrar |
| `ContadorAsesoria/MainWindow.xaml(.cs)` | Búsqueda periódica y aviso (hoy, una franja abajo) |
| `Views/Configuracion/ConfiguracionUserControl` | Botón "Buscar actualizaciones" |
| `ContadorAsesoria.UnitTests/ActualizadorTests.cs` | Pruebas |
| `publicar.ps1` | Compila en local un único `.exe` y lo publica en GitHub Releases |

Solo se actualiza la versión publicada como `.exe` único; al ejecutar desde Visual Studio no hace nada.

## Qué falta

- [ ] Que **pregunte antes de instalar**. Ahora descarga sola e instala al cerrar sin preguntar.
- [ ] Mover el aviso a la **cabecera, a la derecha** (diseño D): icono, "Versión X disponible", botón
      "Instalar ahora" y una ✕ para dejarlo. Con la ✕ no se instala y vuelve a salir en el siguiente arranque.
- [ ] Confirmar que nunca aparece ni reinicia con una gestión en curso.
- [ ] Probar una actualización real de principio a fin (1.1.0 → 1.1.1) en **un solo equipo** antes de extenderla.
- [ ] Primera instalación en cada equipo: copiar a mano el `.exe` en la carpeta actual.

## Requisitos para publicar

- Repositorio público (la aplicación consulta las releases sin credenciales).
- SDK de .NET 8 y GitHub CLI (`gh`) en el equipo desde el que se publica.
- Subir `<Version>` en el `.csproj`, hacer push a `master` y ejecutar `./publicar.ps1`.

## Límites conocidos

El ejecutable no está firmado:

- **SmartScreen** avisa si se descarga con el navegador; la descarga desde la propia aplicación no debería avisar.
- **Smart App Control**, si está activo en el equipo, puede bloquearlo. También bloquearía los archivos copiados
  a mano, y no admite excepciones por aplicación.
