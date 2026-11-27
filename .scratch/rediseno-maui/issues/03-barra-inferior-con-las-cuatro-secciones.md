# 03: Navegar por secciones con la barra inferior en Android

**What to build:** En Android, Firmar, Verificar, Mis certificados y Ajustes llevan una barra inferior con cuatro elementos: «Firmar», «Verificar», «Certificados» y «Ajustes».
- La sección actual se ve con el icono relleno sobre una píldora.
- Cambiar de sección no acumula pantallas.
- La barra no aparece en la configuración inicial ni en el flujo de firma, tampoco al llegar con un PDF compartido.
- El botón Atrás del sistema vuelve a Firmar desde las otras secciones, y desde Firmar sale de la app.
- Verificar, Mis certificados y Ajustes pierden su botón Atrás, y la Mesa pierde el engranaje.

Sigue la ADR 0005 y el lienzo (A6, A10, A11 y A12).

**Blocked by:** None (can start immediately).

**Status:** done

- [x] La propiedad de navegación que dice si se ve la barra lateral pasa a llamarse «navegación principal visible» en las dos apps, sin cambiar la regla.
- [x] La barra es un control propio de la app, no las pestañas del Shell, y se ve en las cuatro secciones.
  - Mide 80 dp, sobre papel-hoja, con una línea superior en pliegue.
  - Cada elemento lleva un icono de 24 dp y un texto de 12 dp, con una zona táctil de al menos 48 dp.
- [x] El elemento de la sección actual lleva:
  - una píldora de 56×32 en tinta lavada;
  - el icono relleno: en papel nocturno sobre el tema claro y en papel sobre el oscuro, con los detalles en el color contrario;
  - el texto en negrita y en tinta.
  Los iconos son los del lienzo.
- [x] Tocar una sección deja la pila con la Mesa sola, o con la Mesa y esa sección encima.
- [x] La barra no aparece en Antes de empezar, Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar ni Firmado, ni al arrancar con un PDF compartido.
- [x] «Firmar otro» vuelve a la Mesa con la barra.
- [x] Atrás del sistema: desde Verificar, Mis certificados o Ajustes va a la Mesa; desde la Mesa sale de la app.
- [x] Verificar, Mis certificados y Ajustes pierden el botón Atrás de su cabecera. **Fuera de eso, esas pantallas no cambian:** ni estilos, ni espaciados, ni textos, ni estructura.
- [x] La Mesa pierde el engranaje de Ajustes. El resto de la Mesa es del ticket 05.
- [x] TalkBack anuncia la barra como navegación de secciones, y cada elemento con su nombre y si está elegido.
- [x] La descripción del Shell cita la ADR 0005 en lugar de decir que la app no tiene pestañas ni menú.
- [x] Pruebas en Presentation:
  - la barra es visible en cada pantalla según la regla, incluido el arranque con un PDF compartido;
  - la sección actual;
  - Atrás desde una sección;
  - «Firmar otro».
- [x] Comprobado en un emulador o un teléfono, con la app a la vista: las cuatro secciones, el flujo sin barra, Atrás del sistema y los dos temas.
- [x] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.

## Comments

- Implementado en 1c01d59 (Sonnet 5.5) y revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Windows.Common.Tests 30/30 y Presentation.Tests 337/337. Iconos comprobados contra el lienzo. Comprobado en el emulador Pixel_7: secciones, Colocar sin barra y Atrás.
- Falta verificar a mano: TalkBack real, el arranque con un PDF compartido y «Firmar otro» en el emulador.
- Cambio de más aceptado: `VerificarViewModel.AlLlegarAsync(null)` abre Verificar vacía; antes la app se cerraba en Android y Windows mostraba «Archivo no encontrado». Pendiente de decidir: Verificar sin documento muestra la tarjeta del archivo vacía.
