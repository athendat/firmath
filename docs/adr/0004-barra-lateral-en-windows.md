# Barra lateral con destinos de primer nivel en Windows

La fase 1 hizo de la Mesa la única pantalla principal, "sin pestañas ni menú lateral" (historia 17 del spec de la fase 1). Desde ella se llegaba a Verificar, Mis certificados y Ajustes con una píldora del certificado, un engranaje y un enlace, y cada una de esas pantallas volvía a la Mesa. El diseño "FIRMATH — Pantallas" sustituye eso en Windows por una barra lateral con cuatro destinos de primer nivel (Firmar, Verificar, Mis certificados y Ajustes) y la tarjeta del certificado predeterminado al pie.

La adoptamos porque en una ventana de escritorio maximizada los cuatro destinos caben siempre a la vista. Verificar deja de ser un enlace escondido al final de la Mesa, y la navegación es la que el usuario conoce de Configuración o del Explorador de Windows 11. La barra se oculta en la configuración inicial (Bienvenida, Importar certificado, Crear mi firma) y en el flujo de firma (Colocar, Confirmar, Firmado), para no distraer cuando se está haciendo una sola cosa. Esta decisión sustituye a la historia 17 solo en Windows: Android, en la etapa 2, decidirá su propia navegación.

## Consequences

- La navegación distingue entre destinos de primer nivel y pantallas de un flujo. Elegir un destino de primer nivel reemplaza la pila, no apila encima de la Mesa.
- Desaparecen de la Mesa la píldora del certificado y el engranaje, y de Ajustes, Verificar y Mis certificados el "Volver a la Mesa".
