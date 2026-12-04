# Barra inferior con las secciones en Android

La historia 17 de la fase 1 hizo de la Mesa la única pantalla principal, sin pestañas ni menú lateral. El ADR 0004 la sustituyó en Windows por una barra lateral y dejó la decisión de Android a la etapa 2. En Android adoptamos una barra de navegación inferior con las cuatro secciones: Firmar, Verificar, Certificados (la pantalla se titula «Mis certificados») y Ajustes. A partir de 600 dp de ancho la barra se convierte en un riel lateral. La alternativa era conservar la Mesa como raíz con accesos a las demás pantallas. Elegimos la barra para que la navegación sea la misma que en Windows, ya que la regla de qué pantallas la muestran vive en Presentation y la comparten las dos apps, y porque es la navegación que el usuario conoce de las apps de Android.

## Consequences

- La barra se oculta en la configuración inicial (Antes de empezar, Bienvenida, Importar certificado, Crear mi firma) y en el flujo de firma (Colocar, Confirmar, Firmado), también cuando se llega con un PDF abierto desde otra app.
- El botón Atrás del sistema vuelve a Firmar desde Verificar, Certificados o Ajustes. Desde Firmar, sale de la app. Por eso esas tres pantallas no tienen botón Atrás propio.
- Mientras el teclado está abierto, la barra se oculta en cualquier sección, también en Ajustes. Ajustes conserva la barra porque es una sección como las demás.
- El icono de la sección elegida va relleno: con tinta en el tema claro y con papel en el oscuro.
- La tarjeta del certificado predeterminado, que en Windows va al pie de la barra lateral, va en Android arriba de la Mesa. El icono de Certificados no lleva insignia de «vence pronto».
- Sustituye en Android a la historia 17, como el ADR 0004 la sustituyó en Windows.

## Nota (2026-12-03, #35)

Desde el ADR 0007 no hay tema oscuro en la 1.0: el icono de la sección elegida va relleno solo en tinta. El relleno en papel para el tema oscuro, de esta decisión, ya no aplica.

## Nota (2026-12-04, #59)

El ADR 0008 vuelve a tener tema oscuro, así que el relleno en papel del icono de la sección elegida vuelve a aplicarse en Papel nocturno, como dice la decisión de arriba. El ADR 0008 sustituye al 0007.
