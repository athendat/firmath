# 03: "Del sistema" pasa a "Como Windows", con control segmentado

Spec: `.scratch/rediseno-winui/spec.md` (historias 16–18, 31–33).

**What to build:** El tercer tema se llama "Como Windows" en todas partes y sigue siendo el tema por defecto. Quien tenía guardado "Del sistema" sigue en el mismo tema tras actualizar. En Ajustes, el tema se elige con un control segmentado (Claro | Oscuro | Como Windows) en lugar de tres botones de opción. Por ahora, Como Windows se ve igual que el antiguo "Del sistema": el aspecto nativo llega en el ticket 04.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [x] El valor del tema se llama Como Windows en el dominio, los textos y los ajustes. Usar el vocabulario del glosario (sección Interfaz).
- [x] Como Windows es el valor por defecto en instalaciones nuevas.
- [x] Los ajustes guardados con el valor antiguo se leen como Como Windows.
- [x] En Ajustes, el tema se elige con un control segmentado de tres opciones, con el elegido destacado. El cambio se aplica al instante y se guarda, como hoy.
- [x] El control segmentado se recorre con teclado y anuncia cada opción y cuál está elegida al lector de pantalla.
- [x] Pruebas en Presentation: valor por defecto, lectura del valor antiguo y etiqueta "Como Windows".
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
