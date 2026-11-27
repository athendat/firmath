# 10: Arranque de Android con el crédito de ATHENDAT en el splash del sistema

**What to build:** Al abrir FIRMATH en Android, el splash del sistema muestra el icono sobre fondo papel en lugar de azul tinta, y en papel nocturno si el teléfono está en modo noche. En Android 12 o posterior lleva abajo, discreto, «Desarrollado por ATHENDAT» como imagen de marca del propio splash. No hay pantalla de arranque propia. El splash dura al menos 2 s.

Decisión del usuario del 2026-11-27, que sustituye la pantalla propia del lienzo A2. Ver «Arranque de Android» en `preparacion.md` y la sección Arranque del spec.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] El splash del sistema usa el color papel y el símbolo de FIRMATH en tinta. En modo noche usa papel nocturno, con el símbolo en la tinta nocturna. Deja de usarse `#1E2C6E` como fondo.
- [x] En Android 12 o posterior, el splash lleva abajo la imagen de marca «Desarrollado por ATHENDAT», en grafito suave (en su versión nocturna para el modo noche). Va en un tema propio que hereda de `Maui.SplashTheme`, con `android:windowSplashScreenBrandingImage` en `values-v31` (sin `values-night-v31`, que no hace falta: la imagen y su color cambian solos con el modo noche), y `MainActivity` usa ese tema.
- [ ] En versiones anteriores a Android 12, el splash se ve como hasta ahora pero con el fondo papel, y la app no falla.
- [x] El splash dura al menos 2 s, con AndroidX SplashScreen (`InstallSplashScreen` y `SetKeepOnScreenCondition`). El mínimo sale del modelo de arranque de Presentation y se prueba allí si cambia algo.
- [x] No hay pantalla de arranque propia. Al terminar, la app va a la Mesa, a Antes de empezar, a la Bienvenida o al flujo de firma con el PDF compartido, igual que hoy.
- [x] Un fallo de arranque se ve dentro de la app, nunca en un diálogo.
- [ ] Comprobado en un emulador o un teléfono con Android 12 o posterior, en modo claro y en modo noche, y si es posible también con uno anterior.
- [x] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.

## Comments

- Implementado en 84c5b85 (Sonnet 5.5), con la corrección 08b419b (Haiku 5.5): el tema de después del splash es `Maui.MainTheme.NoActionBar`, sin barra de acción. Revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Presentation.Tests 336/336. Comprobado en el emulador Pixel_7 con Android 16, en modo claro y en modo noche: fondo papel o papel nocturno, símbolo y crédito abajo.
- Falta verificar a mano: el arranque con un PDF compartido y el splash en Android anterior a 12 (en el Redmi Note 8 Pro no se ve barra de acción). Queda abierta la revisión del tema en ese teléfono físico, donde el modo oscuro de MIUI cambia los colores.
- Revisión de código de la etapa: no hay `values-night-v31` porque la imagen de marca ya sigue el modo noche; el spec y el criterio lo recogen. La barra de estado del splash sigue el modo noche (7e6e073).
