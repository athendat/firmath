# 08: El pie de Ajustes muestra la versión real y el crédito de Athendat

**What to build:** En las dos apps, el pie de Ajustes conserva «Editar mi firma» y debajo muestra «FIRMATH {versión} desarrollada por», con el isotipo de Athendat y el enlace «Athendat», que abre athendat.cu. La versión es la real de la app instalada; en Android hoy sale un «1.0» fijo. Además, en la Bienvenida de Windows, los iconos de «Qué necesitas» pasan al azul de marca, que no cambia con el acento. Lienzo: A12.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] Hay un solo texto de pie, común a las dos apps, formado con el servicio de versión del producto. Desaparecen el texto actual de Windows («… de ATHENDAT · firmath.cu») y los textos móviles con la versión fija.
- [x] El enlace a Athendat reutiliza el nombre, la dirección y el texto de ayuda de la Bienvenida.
- [x] Ajustes de Android:
  - «Editar mi firma» queda igual;
  - debajo va la línea nueva en tamaño de nota y grafito suave, con «FIRMATH» en Fraunces y tinta, el isotipo y «Athendat» como enlace en el color de marca de Athendat;
  - el color de marca de Athendat se añade a Papel y a Papel nocturno, con los mismos valores que en Windows.
- [x] Ajustes de Windows: el mismo pie, con el isotipo y el enlace de la Bienvenida. No cambia nada más de Ajustes.
- [x] Bienvenida de Windows: los iconos de «Qué necesitas» usan la tinta de marca en lugar de la tinta que sigue al acento.
- [x] Pruebas en Presentation de que el pie lleva la versión real.
- [x] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.

## Comments

- Implementado en 3128817 (Haiku 5.5) y revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Windows.Common.Tests 30/30 y Presentation.Tests 336/336. En el emulador, el pie dice «FIRMATH 0.2.0 desarrollada por [isotipo] Athendat» en los dos temas, y «Editar mi firma» no cambia.
- Falta verificar a mano: el pie de Ajustes y los iconos de la Bienvenida en Windows.
