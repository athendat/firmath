# 21: Verificar, Ajustes y recientes en Android

**What to build:** En Android, el usuario verifica PDF recibidos, cambia sus ajustes y abre sus firmados recientes, con el mismo comportamiento que en Windows. Los PDF protegidos y dañados se tratan igual. Spec: historias 26 a 33, 67 a 77 y 83 a 90; decisiones de MAUI.

**Blocked by:** 08, 09, 16, 18

**Status:** resolved

- [ ] `ISettingsStore` e `IRecentDocumentsStore` en MAUI. Los recientes guardan un permiso persistente sobre la URI de cada archivo.
- [ ] Pantallas con los textos del diseño móvil:
  - Verificar, con su resumen, las tarjetas, "Detalles técnicos" y "Comprobar de nuevo";
  - Ajustes, sin el interruptor "Firmar desde Compartir", con las filas de sello de tiempo ("…el documento nunca sale de tu teléfono.") y "Archivos › FIRMATH › Firmados";
  - la lista "Firmados hace poco" en la Mesa;
  - el enlace "¿Recibiste un PDF firmado? Verifícalo".
- [ ] Los estados "PDF protegido" y "PDF dañado" en la Mesa al abrir, "Ya no encontramos este archivo." en Verificar, y el aviso de Firmado sin sello de tiempo.
- [ ] El tema Claro, Oscuro (Papel nocturno) o Del sistema se aplica en MAUI.
- [ ] Comprobación manual: verificar un PDF firmado con XETID y otro modificado, cambiar el tema y reabrir un reciente después de reiniciar la app.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 9d943de Fusiona ticket 21: verificar, ajustes y recientes en Android. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
