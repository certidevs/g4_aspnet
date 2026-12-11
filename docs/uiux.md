# Rama `uiux`: mejoras visuales (opcional)

Esta rama es un regalo de los profes para la presentación: pule el aspecto de la aplicación sin tocar la lógica. Es **opcional**: podéis fusionarla o ignorarla.

## Qué cambia y por qué

- **Vuestro logo, más nítido**: en la barra lateral se usa vuestra versión plana (`LogoZolveSolutions-transparente.webp`) en blanco, a tamaño más contenido y con el nombre al lado. También es ahora el favicon.
- **Fondo neutro con tarjetas blancas**: el verde menta apagaba todo; ahora el contenido destaca.
- **Login y registro** con panel de marca a la izquierda (propuesta de valor) y formulario a la derecha. «Password» pasa a «Contraseña».
- **Sidebar** más limpia: marca compacta, enlace activo con barra de acento.
- **Tablas**: cabeceras claras, más aire, hover suave y filtros de tickets agrupados.
- **Etiquetas con un color por significado**: prioridad (Urgente rojo, Alta naranja, Media ámbar, Baja gris) y estado (Abierto, En progreso, Espera de cliente, Resuelto, Cerrado).
- **KPIs del inicio** más ordenados y **pie de página** con información útil.

Casi todo vive en `wwwroot/css/uiux.css`, que se carga después de vuestro CSS. Si quitáis ese `<link>`, la app vuelve a verse como antes.

## Archivos tocados

- Nuevos: `wwwroot/css/uiux.css`, `docs/uiux.md`.
- Vistas (cambios mínimos): `Shared/_Layout`, `Shared/_AuthLayout`, `Account/Login`, `Account/Register`, `Tickets/Index`, `Tickets/Details`, `Projects/Details`, `Categories/Details` (solo clases nuevas en las etiquetas).

No se han tocado controladores, modelos, servicios, datos ni rutas.

## Cómo fusionarla

```bash
git checkout main && git pull && git merge origin/uiux
```

Si hay conflictos en alguna vista, quedaos con vuestra versión y añadid solo las clases nuevas. ¡Mucha suerte el lunes!
