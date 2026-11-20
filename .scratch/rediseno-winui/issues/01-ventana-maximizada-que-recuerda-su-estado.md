# 01: Ventana maximizada que recuerda su estado

Spec: `.scratch/rediseno-winui/spec.md` (historias 12–15).

**What to build:** La primera vez, FIRMATH abre con la ventana maximizada. Si después el usuario cambia su tamaño, al cerrarla se recuerda si quedó maximizada o su tamaño y posición, y la siguiente vez abre igual. Si el rectángulo guardado ya no cae en ningún monitor visible (por ejemplo, porque se desconectó un monitor), abre maximizada en el monitor principal. "Pantalla completa" significa maximizada, no el modo F11.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] El estado de la ventana forma parte de los ajustes del usuario: maximizada, o tamaño y posición en píxeles independientes del DPI. Los ajustes guardados sin este dato siguen leyéndose.
- [x] Sin estado guardado, la ventana abre maximizada.
- [x] Con estado guardado, la ventana se restaura: maximizada si quedó así, y si no con su tamaño y posición.
- [x] Si el rectángulo guardado no cae en ningún monitor visible, abre maximizada en el monitor principal.
- [x] El estado se guarda al cerrar la ventana.
- [x] Pruebas en Presentation para los tres casos (sin estado, con estado, fuera de los monitores), sin depender de WinUI.
- [x] El cambio sin commit que maximiza siempre en el arranque queda sustituido por esta lógica.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

- 2026-11-20: Hecho. Implementación `0111f2b` (Sonnet 5.5) y corrección `0a9001a` (Haiku 5.5): la conversión a DIP se ancla al origen de cada monitor, `DisplayArea.FindAll()` se recorre con índice y el estado de la ventana nunca bloquea el arranque ni el cierre. Fusionado en `main` con el commit `d80dcbc`. Revisión: build x64 con 0 errores y 0 advertencias, y todas las pruebas en verde. Falta verificar a mano: abre maximizada la primera vez, se restaura tras cerrar, y vuelve al monitor principal si el guardado ya no está.
