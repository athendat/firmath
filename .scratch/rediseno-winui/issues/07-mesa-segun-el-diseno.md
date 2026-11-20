# 07: Mesa según el diseño

Spec: `.scratch/rediseno-winui/spec.md` (historias 50–56).

**What to build:** La Mesa se ve como en el diseño "FIRMATH — Pantallas":

- "Firmar un documento" y debajo "Paso 1 de 3 · Abre el PDF", directamente sobre el fondo, sin tarjeta alrededor.
- El enlace "¿Recibiste un PDF firmado? Verifícalo" junto al título.
- Una zona de arrastre más baja si hay documentos recientes y más alta si no.
- Filas de 56 px en "Firmados hace poco".

**Blocked by:** 06 (Tarjeta del certificado al pie de la barra).

**Status:** ready-for-agent

- [ ] Se quita la tarjeta que envuelve el título y la zona de arrastre.
- [ ] Bajo el título aparece "Paso 1 de 3 · Abre el PDF", y a la derecha del título el enlace a Verificar con su texto del diseño.
- [ ] La zona de arrastre mide 280 px con recientes y 420 px sin ellos. Su texto y su estado al arrastrar no cambian.
- [ ] Sin recientes se muestra el texto "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva."
- [ ] Cada fila de "Firmados hace poco" mide 56 px y muestra icono, nombre, dónde quedó la firma ("Página N" o "Sin firma visible") y cuándo, en hora local con el formato relativo que ya usa la app. Al pulsarla se abre en Verificar.
- [ ] Pruebas en Presentation: línea de paso, altura según recientes y datos de cada fila.
- [ ] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
