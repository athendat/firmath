# 05: Barra lateral con los cuatro destinos

Spec: `.scratch/rediseno-winui/spec.md` (historias 34–35, 40–49). ADR 0004.

**What to build:** La ventana principal tiene una barra lateral con Firmar, Verificar, Mis certificados y Ajustes, cada uno con su icono. Marca la sección actual y lleva a cualquiera con un clic. Cambiar de sección no acumula pantallas detrás. La barra se oculta durante la configuración inicial (Bienvenida, Importar certificado, Crear mi firma) y el flujo de firma (Colocar, Confirmar, Firmado), y en ventanas estrechas se compacta a solo iconos.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] La navegación de Presentation distingue los destinos de primer nivel (Mesa, Verificar, Mis certificados, Ajustes) de las demás pantallas. Elegir un destino de primer nivel reemplaza la pila por ese destino.
- [x] El estado de navegación expone si la barra lateral debe verse (solo en destinos de primer nivel) y cuál es el destino actual.
- [x] La ventana principal usa el panel de navegación lateral nativo de WinUI, a la izquierda y debajo de la barra de título propia, con los cuatro destinos y sus iconos. Marca el destino actual y pasa a modo compacto en ventanas estrechas.
- [x] La barra se oculta en Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar y Firmado, incluido el arranque con un PDF desde "Firmar con FIRMATH".
- [x] "Firmar otro" en Firmado vuelve a la Mesa con la barra visible.
- [x] Desaparecen "Volver a la Mesa" en Ajustes, Verificar y Mis certificados, y el engranaje de la Mesa. Las pantallas de flujo conservan "Atrás" y "Cancelar".
- [x] La barra se recorre con Tab y las flechas y se anuncia como navegación de secciones.
- [x] Pruebas de navegación en Presentation: reemplazo de pila, visibilidad de la barra en cada pantalla, destino actual y arranque desde el Explorador.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

- 2026-11-20: Hecho. Implementación `50c22e9` (Opus 5.5) y corrección `5cfcfe7` (Haiku 5.5, issue 11: monitores con EnumDisplayMonitors), fusionadas en `main` con el commit `382ce15`. Revisión: build x64 con 0 errores y 0 advertencias, Android compila y todas las pruebas están en verde (Presentation 288). La pila queda `[Mesa]` o `[Mesa, destino]`, porque la Mesa sigue siendo la raíz por Android. Fallo conocido: issue 10 (athendat/firmath#2), la app se cierra al cambiar de tema; el usuario decidió dejarlo abierto. Falta verificar a mano: Narrator, Windows 10 y el menú real del Explorador.
