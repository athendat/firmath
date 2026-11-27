# 03: Navegar por secciones con la barra inferior en Android

**What to build:** En Android, Firmar, Verificar, Mis certificados y Ajustes llevan una barra inferior con cuatro elementos: «Firmar», «Verificar», «Certificados» y «Ajustes».
- La sección actual se ve con el icono relleno sobre una píldora.
- Cambiar de sección no acumula pantallas.
- La barra no aparece en la configuración inicial ni en el flujo de firma, tampoco al llegar con un PDF compartido.
- El botón Atrás del sistema vuelve a Firmar desde las otras secciones, y desde Firmar sale de la app.
- Verificar, Mis certificados y Ajustes pierden su botón Atrás, y la Mesa pierde el engranaje.

Sigue la ADR 0005 y el lienzo (A6, A10, A11 y A12).

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [ ] La propiedad de navegación que dice si se ve la barra lateral pasa a llamarse «navegación principal visible» en las dos apps, sin cambiar la regla.
- [ ] La barra es un control propio de la app, no las pestañas del Shell, y se ve en las cuatro secciones.
  - Mide 80 dp, sobre papel-hoja, con una línea superior en pliegue.
  - Cada elemento lleva un icono de 24 dp y un texto de 12 dp, con una zona táctil de al menos 48 dp.
- [ ] El elemento de la sección actual lleva:
  - una píldora de 56×32 en tinta lavada;
  - el icono relleno: en papel nocturno sobre el tema claro y en papel sobre el oscuro, con los detalles en el color contrario;
  - el texto en negrita y en tinta.
  Los iconos son los del lienzo.
- [ ] Tocar una sección deja la pila con la Mesa sola, o con la Mesa y esa sección encima.
- [ ] La barra no aparece en Antes de empezar, Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar ni Firmado, ni al arrancar con un PDF compartido.
- [ ] «Firmar otro» vuelve a la Mesa con la barra.
- [ ] Atrás del sistema: desde Verificar, Mis certificados o Ajustes va a la Mesa; desde la Mesa sale de la app.
- [ ] Verificar, Mis certificados y Ajustes pierden el botón Atrás de su cabecera. **Fuera de eso, esas pantallas no cambian:** ni estilos, ni espaciados, ni textos, ni estructura.
- [ ] La Mesa pierde el engranaje de Ajustes. El resto de la Mesa es del ticket 05.
- [ ] TalkBack anuncia la barra como navegación de secciones, y cada elemento con su nombre y si está elegido.
- [ ] La descripción del Shell cita la ADR 0005 en lugar de decir que la app no tiene pestañas ni menú.
- [ ] Pruebas en Presentation:
  - la barra es visible en cada pantalla según la regla, incluido el arranque con un PDF compartido;
  - la sección actual;
  - Atrás desde una sección;
  - «Firmar otro».
- [ ] Comprobado en un emulador o un teléfono, con la app a la vista: las cuatro secciones, el flujo sin barra, Atrás del sistema y los dos temas.
- [ ] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.
