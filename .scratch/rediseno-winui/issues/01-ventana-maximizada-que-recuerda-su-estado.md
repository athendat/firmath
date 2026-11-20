# 01: Ventana maximizada que recuerda su estado

Spec: `.scratch/rediseno-winui/spec.md` (historias 12–15).

**What to build:** La primera vez, FIRMATH abre con la ventana maximizada. Si después el usuario cambia su tamaño, al cerrarla se recuerda si quedó maximizada o su tamaño y posición, y la siguiente vez abre igual. Si el rectángulo guardado ya no cae en ningún monitor visible (por ejemplo, porque se desconectó un monitor), abre maximizada en el monitor principal. "Pantalla completa" significa maximizada, no el modo F11.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [ ] El estado de la ventana forma parte de los ajustes del usuario: maximizada, o tamaño y posición en píxeles independientes del DPI. Los ajustes guardados sin este dato siguen leyéndose.
- [ ] Sin estado guardado, la ventana abre maximizada.
- [ ] Con estado guardado, la ventana se restaura: maximizada si quedó así, y si no con su tamaño y posición.
- [ ] Si el rectángulo guardado no cae en ningún monitor visible, abre maximizada en el monitor principal.
- [ ] El estado se guarda al cerrar la ventana.
- [ ] Pruebas en Presentation para los tres casos (sin estado, con estado, fuera de los monitores), sin depender de WinUI.
- [ ] El cambio sin commit que maximiza siempre en el arranque queda sustituido por esta lógica.
- [ ] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
