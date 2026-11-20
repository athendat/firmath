# 03: "Del sistema" pasa a "Como Windows", con control segmentado

Spec: `.scratch/rediseno-winui/spec.md` (historias 16–18, 31–33).

**What to build:** El tercer tema se llama "Como Windows" en todas partes y sigue siendo el tema por defecto. Quien tenía guardado "Del sistema" sigue en el mismo tema tras actualizar. En Ajustes, el tema se elige con un control segmentado (Claro | Oscuro | Como Windows) en lugar de tres botones de opción. Por ahora, Como Windows se ve igual que el antiguo "Del sistema": el aspecto nativo llega en el ticket 04.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] El valor del tema se llama Como Windows en el dominio, los textos y los ajustes. Usar el vocabulario del glosario (sección Interfaz).
- [x] Como Windows es el valor por defecto en instalaciones nuevas.
- [x] Los ajustes guardados con el valor antiguo se leen como Como Windows.
- [x] En Ajustes, el tema se elige con un control segmentado de tres opciones, con el elegido destacado. El cambio se aplica al instante y se guarda, como hoy.
- [x] El control segmentado se recorre con teclado y anuncia cada opción y cuál está elegida al lector de pantalla.
- [x] Pruebas en Presentation: valor por defecto, lectura del valor antiguo y etiqueta "Como Windows".
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

- 2026-11-20: Hecho. Implementación `1902e8e` (Sonnet 5.5) y corrección `e45b5f0` (Haiku 5.5), fusionadas en `main` con el commit `a4701d4`. La corrección, decidida por el usuario, hace que Android siga mostrando "Del sistema" (`Ajustes_TemaDelSistemaAndroid`) hasta la etapa 2. Revisión: build x64 con 0 errores y 0 advertencias, MAUI Android compila y todas las pruebas están en verde (Presentation 273). El agente lo verificó en la app: lectura de "DelSistema", ratón, teclado y UI Automation. Falta verificar a mano: Narrator real.
