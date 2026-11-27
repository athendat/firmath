# 01: El tercer tema conserva la elección del usuario con su nombre correcto

**What to build:** El tercer tema se llama «del sistema» en el modelo compartido, en lugar de «como Windows». Las etiquetas no cambian: «Como Windows» en Windows y «Del sistema» en Android. Quien lo tenía elegido sigue en él tras actualizar, en las dos apps. El tema claro y el oscuro no cambian.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] El tercer valor del tema se llama «del sistema» en el modelo compartido y en todos sus usos, en las dos apps y en las pruebas.
- [x] Las propiedades y comandos de Ajustes que llevan ese nombre se renombran igual, con sus enlaces en las dos apps.
- [x] Los ajustes guardados con «ComoWindows» o «DelSistema» se leen como el tercer tema, y «Claro» y «Oscuro» como hoy. Al guardar se escribe «DelSistema».
- [x] Ningún texto visible cambia, ni en Windows ni en Android.
- [x] Los valores por defecto (tema claro, recordar colocación activado, comprobar en línea desactivado y sello de tiempo activado) no cambian.
- [x] Pruebas en Presentation: que se lee cada valor guardado, que se escribe el valor nuevo y que el tercer tema se puede elegir desde Ajustes.
- [x] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.

## Comments

- Implementado en fb71555 (Sonnet 5.5) y revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Windows.Common.Tests 29/29 y Presentation.Tests 326/328. Los 2 fallos de `MiCertificadoEnLaMesaTests` también ocurren en main: la prueba formatea la fecha en UTC y la app en hora local, así que fallan entre las 19:00 y las 24:00 de Cuba.
