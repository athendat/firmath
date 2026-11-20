# 07: Mesa según el diseño

Spec: `.scratch/rediseno-winui/spec.md` (historias 50–56).

**What to build:** La Mesa se ve como en el diseño "FIRMATH — Pantallas":

- "Firmar un documento" y debajo "Paso 1 de 3 · Abre el PDF", directamente sobre el fondo, sin tarjeta alrededor.
- El enlace "¿Recibiste un PDF firmado? Verifícalo" junto al título.
- Una zona de arrastre más baja si hay documentos recientes y más alta si no.
- Filas de 56 px en "Firmados hace poco".

**Blocked by:** 06 (Tarjeta del certificado al pie de la barra).

**Status:** done

- [x] Se quita la tarjeta que envuelve el título y la zona de arrastre.
- [x] Bajo el título aparece "Paso 1 de 3 · Abre el PDF", y a la derecha del título el enlace a Verificar con su texto del diseño.
- [x] La zona de arrastre mide 280 px con recientes y 420 px sin ellos. Su texto y su estado al arrastrar no cambian.
- [x] Sin recientes se muestra el texto "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva."
- [x] Cada fila de "Firmados hace poco" mide 56 px y muestra icono, nombre, dónde quedó la firma ("Página N" o "Sin firma visible") y cuándo, en hora local con el formato relativo que ya usa la app. Al pulsarla se abre en Verificar.
- [x] Pruebas en Presentation: línea de paso, altura según recientes y datos de cada fila.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

- 2026-11-20: Hecho. Implementación `14586eb` y `e785948` (Sonnet 5.5, rebasada sobre `f227aff`), fusionada en `main` con el commit `a04db1d`. También se quitó el aviso grande de vencimiento de la Mesa WinUI: el diseño no lo tiene y la tarjeta de la barra ya avisa. Lo decidió el usuario en el ticket 06. Revisión: build x64 con 0 errores y 0 advertencias, y todas las pruebas en verde (Presentation 296). Verificado a la vista, con recientes y sin ellos: zonas de 280 y 420 px, filas de 56 px y una fila que abre Verificar. Android no se compiló, por decisión del usuario.
