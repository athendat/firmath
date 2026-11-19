# 16: Firmados hace poco en Windows

**What to build:** La Mesa muestra "Firmados hace poco" con los últimos 10 firmados. Al tocar uno se abre en Verificar. Si el archivo ya no existe, desaparece de la lista y Verificar lo explica. Sin recientes, la Mesa muestra su texto de ayuda. Spec: historias 26 a 29.

**Blocked by:** 08

**Status:** resolved

- [ ] `IRecentDocumentsStore` en Core, implementado en Windows.Common. Guarda ruta, nombre, página o "Sin firma visible", y fecha. Como máximo 10, el más reciente primero.
- [ ] FirmarDocumento añade el firmado a recientes.
- [ ] La lista de la Mesa usa los textos del diseño. Sin recientes muestra "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva."
- [ ] Al tocar un reciente se abre en Verificar. Si no existe, se quita de la lista y Verificar muestra en ámbar "Ya no encontramos este archivo."
- [ ] Pruebas:
  - S1: el límite de 10 y el orden.
  - S3: abrir un reciente y el caso del archivo que no existe.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: b1809a6 Fusiona ticket 16: firmados hace poco en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
