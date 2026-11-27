# 04: Riel lateral en pantallas anchas y barra oculta con el teclado

**What to build:** En una tablet o con el teléfono en horizontal (600 dp o más de ancho), las cuatro secciones se muestran en un riel vertical a la izquierda en lugar de la barra inferior, y la barra y el riel se intercambian al girar. Mientras el teclado del sistema está abierto, la barra o el riel se oculta en cualquier sección, y vuelve al cerrar el teclado. Lienzo: A6c.

**Blocked by:** 03

**Status:** ready-for-agent

- [x] Por debajo de 600 dp de ancho se ve la barra inferior.
- [x] A partir de 600 dp se ve un riel de 88 dp a la izquierda, con los elementos apilados (píldora, icono relleno y texto) y el mismo marcado que la barra.
- [x] Al girar el teléfono, la barra y el riel se intercambian sin reiniciar la pantalla.
- [x] Con el teclado abierto no se ve ni la barra ni el riel, y al cerrarlo vuelven. Comprobado en Ajustes (el sufijo y la dirección del sello) y en Verificar (la contraseña de un PDF).
- [x] El contenido de las secciones cabe junto al riel, sin cortes ni desplazamiento horizontal.
- [x] Comprobado en un emulador o un teléfono, con la app a la vista: en vertical, en horizontal y con el teclado.
- [x] Android compila y todas las pruebas pasan.
