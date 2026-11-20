# 08: Ajustes según el diseño

Spec: `.scratch/rediseno-winui/spec.md` (historias 58–61).

**What to build:** Ajustes se ve como en el diseño: una sola superficie de hasta 760 px de ancho con filas separadas por una línea fina, los mismos ajustes de hoy, y al pie el enlace "Editar mi firma" y "FIRMATH 0.1.0 de ATHENDAT" con la versión real.

**Blocked by:** 03 ("Del sistema" pasa a "Como Windows", con control segmentado) y 05 (Barra lateral con los cuatro destinos).

**Status:** ready-for-agent

- [ ] Todos los ajustes van en una sola superficie de 760 px de ancho máximo, con filas separadas por una línea fina.
- [ ] Se conservan todos los ajustes actuales: carpeta de los firmados, sufijo, recordar dónde coloco la firma, comprobar en línea y sello de tiempo con su dirección. No se añade el interruptor "Firmar desde el Explorador".
- [ ] Al pie, el enlace "Editar mi firma" y "FIRMATH <versión> de ATHENDAT", con la versión del paquete.
- [ ] Se ve bien en los tres temas.
- [ ] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
