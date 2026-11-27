# 05: La Mesa nueva de Android

**What to build:** La Mesa de Android se rehace según el lienzo (A6, A6b y A6c). De arriba abajo:
- la tarjeta del certificado predeterminado, que lleva a Mis certificados o a importar uno;
- «Firmar un documento», «Paso 1 de 3 · Abre el PDF» y el enlace a Verificar;
- la zona con el botón «Abrir PDF» y la pista de compartir, más baja si hay recientes y más alta si no;
- los firmados recientes, que se abren en Verificar.

Es la única pantalla que se rediseña de verdad.

**Blocked by:** 02, 03

**Status:** ready-for-agent

- [ ] La tarjeta del certificado reutiliza la lógica actual del certificado en la Mesa:
  - vigente: el titular y «Vigente hasta …»;
  - vence pronto: borde ámbar, icono de aviso y «Vence pronto · quedan N días»;
  - sin certificado: «Importa tu certificado», con borde discontinuo de tinta.
- [ ] Tocar la tarjeta lleva a Mis certificados si hay certificado, y a Importar certificado si no lo hay.
- [ ] Debajo van el título, la línea de paso y el enlace «¿Recibiste un PDF firmado? Verifícalo».
- [ ] La zona de apertura es una tarjeta con borde discontinuo que lleva:
  - el botón «Abrir PDF», con el estilo de FIRMATH (radio 6, 52 dp de alto, negrita);
  - la pista «También desde cualquier app: Compartir → FIRMATH».
- [ ] La zona mide 184 dp con recientes y 300 sin ellos. Esas medidas son de la vista de Android, no del ViewModel.
- [ ] Cada fila de recientes mide 56 dp y lleva icono, nombre (cortado si no cabe) y «Página N · cuándo» o «Sin firma visible · cuándo». Tocarla abre el documento en Verificar.
- [ ] Sin recientes se ve el texto «Aquí verás los documentos que firmes…».
- [ ] Desaparecen la píldora del certificado y el enlace del pie.
- [ ] Se ve bien en Papel, en Papel nocturno y con el riel.
- [ ] Pruebas en Presentation de los estados de la tarjeta y de los datos de los recientes.
- [ ] Comprobado en un emulador o un teléfono, con la app a la vista.
- [ ] Android compila y todas las pruebas pasan.
