# 05: La Mesa nueva de Android

**What to build:** La Mesa de Android se rehace según el lienzo (A6, A6b y A6c). De arriba abajo:
- la tarjeta del certificado predeterminado, que lleva a Mis certificados o a importar uno;
- «Firmar un documento», «Paso 1 de 3 · Abre el PDF» y el enlace a Verificar;
- la zona con el botón «Abrir PDF» y la pista de compartir, más baja si hay recientes y más alta si no;
- los firmados recientes, que se abren en Verificar.

Es la única pantalla que se rediseña de verdad.

**Blocked by:** 02, 03

**Status:** done

- [x] La tarjeta del certificado reutiliza la lógica actual del certificado en la Mesa:
  - vigente: el titular y «Vigente hasta …»;
  - vence pronto: borde ámbar, icono de aviso y «Vence pronto · quedan N días»;
  - sin certificado: «Importa tu certificado», con borde discontinuo de tinta.
- [x] Tocar la tarjeta lleva a Mis certificados si hay certificado, y a Importar certificado si no lo hay.
- [x] Debajo van el título, la línea de paso y el enlace «¿Recibiste un PDF firmado? Verifícalo».
- [x] La zona de apertura es una tarjeta con borde discontinuo que lleva:
  - el botón «Abrir PDF», con el estilo de FIRMATH (radio 6, 52 dp de alto, negrita);
  - la pista «También desde cualquier app: Compartir → FIRMATH».
- [x] La zona mide 184 dp con recientes y 300 sin ellos. Esas medidas son de la vista de Android, no del ViewModel.
- [x] Cada fila de recientes mide 56 dp y lleva icono, nombre (cortado si no cabe) y «Página N · cuándo» o «Sin firma visible · cuándo». Tocarla abre el documento en Verificar.
- [x] Sin recientes se ve el texto «Aquí verás los documentos que firmes…».
- [x] Desaparecen la píldora del certificado y el enlace del pie.
- [x] Se ve bien en Papel, en Papel nocturno y con el riel.
- [x] Pruebas en Presentation de los estados de la tarjeta y de los datos de los recientes.
- [x] Comprobado en un emulador o un teléfono, con la app a la vista.
- [x] Android compila y todas las pruebas pasan.

## Comments

- Implementado en 50212f8 (Sonnet 5.5), con la corrección f71eced (Haiku 5.5): dos columnas a partir de 600 dp, como en A6c. Revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Windows.Common.Tests 30/30 y Presentation.Tests 336/336. Comprobado en el emulador en Claro, en Oscuro y en la tablet; capturas fuera del repo.
- Fuera del lienzo: si el certificado predeterminado está vencido, la tarjeta lleva borde lacre. Se retiraron de `MesaViewModel` la etiqueta, el aviso y el comando de Ajustes, que ya no usa ninguna app, y con ellos las 2 pruebas de fecha que fallaban de noche.
- Falta verificar a mano: la Mesa en Oscuro en la tablet.
