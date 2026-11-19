# 20: Crear mi firma, Colocar y Bienvenida en Android

**What to build:** En Android, el usuario ve la Bienvenida la primera vez, crea su firma con el dedo, escribiéndola o con una foto, y la coloca tocando la página y ampliando con los dedos. Firma con la apariencia visible. Spec: historias 1 a 3, 10 a 16, 34, 35, 37, 38 y 40 a 47; decisiones de MAUI.

**Blocked by:** 12, 13, 18

**Status:** resolved

- [ ] `IAppearanceRenderer` en MAUI genera un PNG transparente a 300 ppp. Firma con el dedo, y "Fotografiar mi firma en papel" o "elegir una imagen de la galería".
- [ ] `IPdfPageRenderer` en MAUI, con PdfRenderer de Android.
- [ ] Pantallas con los textos del diseño móvil:
  - Bienvenida ("Todo pasa en tu teléfono, sin conexión");
  - Crear mi firma: pestañas segmentadas, chips "Acompaña tu firma con" y "Gira el teléfono para tener más espacio.";
  - Colocar: "Toca aquí", "Toca donde quieres que aparezca tu firma. Pellizca para ampliar.", aviso "Ya tiene 1 firma válida de…" con "Ver", firma invisible y "Cambiar".
- [ ] Mismo comportamiento que en Windows: no se puede colocar encima de otra firma, "No admite más firmas" con DocMDP P=1, la colocación recordada y Continuar activo o no.
- [ ] Comprobación manual: firmar con la apariencia visible en un PDF con una página girada y abrir el firmado.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 6c27ee7 Fusiona ticket 20: crear mi firma, colocar y bienvenida en Android. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
