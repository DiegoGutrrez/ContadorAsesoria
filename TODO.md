# Pendiente

Propuestas del análisis de diciembre de 2026, por orden de prioridad.

## Fiabilidad

- [ ] **Recuperar la gestión en curso** tras un cuelgue o un apagón. Guardarla en disco al iniciar, pausar y
      reanudar, y ofrecer continuarla al arrancar.
- [ ] **Pasar a .NET 10.** El soporte de .NET 8 terminó en noviembre de 2026. Ojo: habría que instalar el
      runtime nuevo en cada equipo o incluirlo en la carpeta compilada.
- [ ] Avisar de olvidos: cronómetro en marcha con el equipo inactivo o suspendido.
- [ ] Validar los archivos al cambiar sus rutas en Configuración, no solo al arrancar.

## Funciones

- [ ] Filtros en Gestiones por empresa, fechas, tipo y cobrable, con el total de horas.
- [ ] Exportar a Excel lo que se ve en la tabla.
- [ ] Añadir una gestión a mano.
- [ ] Ver y modificar las pausas de una gestión.
- [ ] Pasar los datos a SQLite si crece el volumen o se van a compartir entre equipos.

## Interfaz

- [ ] Selector de fecha en Modificar gestión en lugar de texto.
- [ ] Atajos de teclado: iniciar, pausar, finalizar y guardar.
- [ ] Que Inicio no cambie el alto de la ventana cada vez que se entra; fijar un alto mínimo según el contenido.
- [ ] Usar también en Inicio y Datos las listas rápidas (virtualizadas) de Modificar gestión.

## Limpieza

- [ ] Borrar las ventanas sin uso de `Windows/Opciones` y `Tests/Test.cs`.
- [ ] Quitar el código comentado y los controladores sin uso de `Gestiones`.
- [ ] Unificar los estilos repetidos de las vistas en `Themes/Theme.xaml`.

## En otra rama

- [ ] **Actualización automática**: hecha en la rama `actualizaciones-automaticas`, sin probar en un equipo real.
      Lo que falta está en el `ACTUALIZACIONES.md` de esa rama.

## Descartado

- Instalador, firma del ejecutable y Microsoft Store: es una aplicación interna y se distribuye copiando
  la carpeta compilada (diciembre de 2026).
