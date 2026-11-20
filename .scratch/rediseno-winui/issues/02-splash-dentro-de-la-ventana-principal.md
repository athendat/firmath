# 02: Splash dentro de la ventana principal

Spec: `.scratch/rediseno-winui/spec.md` (historias 1–11).

**What to build:** Al abrir FIRMATH, la ventana principal (maximizada) muestra un splash al estilo de las apps de escritorio modernas. El fondo es el material del tema activo. En el centro van el símbolo de FIRMATH y, debajo, la palabra FIRMATH en la tipografía de marca. Abajo y discreta va la imagen "Desarrollado por ATHENDAT". Cuando la app termina de inicializarse, el splash se funde con la pantalla inicial dentro de la misma ventana, sin saltos y sin fotograma negro. Sustituye a la ventana pequeña de bienvenida actual.

**Blocked by:** 01 (Ventana maximizada que recuerda su estado).

**Status:** done

- [x] El splash es una capa dentro de la ventana principal, no una ventana aparte. Se elimina la ventana de bienvenida de 520×320 y el cambio sin commit del tiempo mínimo.
- [x] La ventana solo se muestra cuando la capa ya está pintada: no aparece ningún fotograma negro.
- [x] Centrados: el símbolo de FIRMATH (unos 64 px) y debajo la palabra FIRMATH en la tipografía de marca.
- [x] Abajo, discreta: la imagen "Desarrollado por ATHENDAT" (el PNG blanco sobre transparente que ya está en los recursos), usada como máscara y teñida con el color de texto del tema efectivo. Se ve oscura en tema claro y clara en tema oscuro.
- [x] El fondo es el material del tema activo: Mica sin tinte en Como Windows (tras el ticket 04) y Mica teñido de papel en Papel y Papel nocturno. En Windows 10, fondo sólido.
- [x] El splash no muestra versión ni barra de progreso. Si la inicialización pasa de 3 s, aparece un indicador de progreso pequeño.
- [x] Se ve como mínimo 2 s.
- [x] Entra y sale con un fundido. Con "Efectos de animación" desactivado en Windows, aparece y desaparece sin animar.
- [x] Si la inicialización falla, el error se muestra dentro de la capa con un botón para cerrar la app, nunca en una ventana emergente. La prueba que prohíbe ventanas emergentes de error sigue pasando.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
- [x] Verificado a mano con un despliegue que incluya los recursos (Visual Studio o el MSIX de `Publicar-FIRMATH.ps1`), en tema claro y oscuro, con capturas.

## Comments

- 2026-11-20: Hecho. Implementación `4b9482b` (Opus 5.5), fusionada en `main` con el commit `e84921b`. Revisión: build x64 con 0 errores y 0 advertencias, y todas las pruebas en verde (Presentation 270). El agente lo verificó con la app abierta: tema claro, tema oscuro y error forzado; capturas de la ventana en `C:\Temp\firmath-capturas`. Falta verificar a mano: con «Efectos de animación» desactivados y en Windows 10.
