# 18: Android, firmar invisible de principio a fin

**What to build:** En Android, el usuario importa su `.p12` desde Archivos o con Compartir → FIRMATH, abre un PDF con "Abrir PDF" o compartiéndolo desde otra app, confirma con su contraseña y obtiene un firmado con firma invisible en Archivos › FIRMATH › Firmados, que puede compartir. Se reutilizan Core, el motor y los ViewModels de Windows. Spec: historias 5, 20, 56 y 64, y la parte de MAUI de las decisiones de implementación.

**Blocked by:** 06, 07

**Status:** resolved

- [ ] `IFilePicker`, `IDispatcher` e `IShareService` en MAUI. FIRMATH es destino de Compartir para PDF y para `.p12`/`.pfx`.
- [ ] Los firmados se guardan en Documents/FIRMATH/Firmados mediante MediaStore, sin pedir permisos de almacenamiento.
- [ ] Pantallas con los textos exactos del diseño móvil: Importar certificado, Mesa ("Abrir PDF", "Compartir → FIRMATH"), Confirmar ("En Archivos › FIRMATH › Firmados…") y Firmado ("Compartir", "Abrir PDF", "Firmar otro"). Botones principales al pie y zonas táctiles de al menos 44 px.
- [ ] Error "Sin espacio en el teléfono", con la salida "Intentar de nuevo".
- [ ] Si la Mesa y Colocar necesitan una variante móvil de su ViewModel, se crea; el resto de ViewModels se comparte.
- [ ] Comprobación manual: firmar un PDF en un emulador o en un dispositivo Android y abrir el firmado.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 492413c Fusiona ticket 18: Android, firmar invisible. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
