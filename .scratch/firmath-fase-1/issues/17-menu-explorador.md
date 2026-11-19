# 17: Menú del Explorador "Firmar con FIRMATH"

**What to build:** El usuario hace clic derecho sobre un PDF en el Explorador, elige "Firmar con FIRMATH" y la app se abre directamente en Colocar con ese documento. Viene siempre activado; no es un ajuste. Spec: historia 19.

**Blocked by:** 13

**Status:** resolved

- [ ] `IShellIntegration` en Presentation, implementado en Windows.Common.
- [ ] Menú moderno de Windows 11 con IExplorerCommand y la identidad del paquete MSIX, declarado en el manifiesto. Entrada clásica de respaldo para el menú antiguo y Windows 10.
- [ ] Si la app se activa con un archivo, va directo a Colocar con ese PDF. Si la app ya estaba abierta, la ventana existente lo recibe.
- [ ] Si el certificado o la apariencia no existen todavía, se pasa por la primera vez y luego se continúa con el PDF.
- [ ] Prueba S3: activar con un archivo navega a Colocar con ese documento.
- [ ] Comprobación manual en Windows 11 y en Windows 10.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 04b1c5d Fusiona ticket 17: menú del Explorador Firmar con FIRMATH. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
