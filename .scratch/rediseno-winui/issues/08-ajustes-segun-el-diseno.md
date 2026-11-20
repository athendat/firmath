# 08: Ajustes según el diseño

Spec: `.scratch/rediseno-winui/spec.md` (historias 58–61).

**What to build:** Ajustes se ve como en el diseño: una sola superficie de hasta 760 px de ancho con filas separadas por una línea fina, los mismos ajustes de hoy, y al pie el enlace "Editar mi firma" y "FIRMATH 0.1.0 de ATHENDAT" con la versión real.

**Blocked by:** 03 ("Del sistema" pasa a "Como Windows", con control segmentado) y 05 (Barra lateral con los cuatro destinos).

**Status:** done

- [x] Todos los ajustes van en una sola superficie de 760 px de ancho máximo, con filas separadas por una línea fina.
- [x] Se conservan todos los ajustes actuales: carpeta de los firmados, sufijo, recordar dónde coloco la firma, comprobar en línea y sello de tiempo con su dirección. No se añade el interruptor "Firmar desde el Explorador".
- [x] Al pie, el enlace "Editar mi firma" y "FIRMATH <versión> de ATHENDAT", con la versión del paquete.
- [x] Se ve bien en los tres temas.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

- 2026-11-20: Hecho. Implementación `e04fc6e` y `81c0f74` (Haiku 5.5), fusionada en `main` con el commit `4e34c0f`. La vista ya cumplía el diseño. El cambio es la versión del pie por la costura `IVersionDelProducto` (paquete MSIX en Windows). El pie conserva "· firmath.cu", como en el diseño, por decisión del usuario. Revisión: build x64 con 0 errores y 0 advertencias, y todas las pruebas en verde (Presentation 294). Verificado a la vista en los tres temas. Android no se compiló, por decisión del usuario.
