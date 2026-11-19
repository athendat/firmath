# 09: Ajustes y su almacenamiento en Windows

**What to build:** El usuario abre Ajustes con el engranaje y cambia la carpeta de los firmados, el sufijo, el tema, "Recordar dónde coloco la firma", "Comprobar certificados en línea" y "Añadir sello de tiempo" con su dirección. Los cambios se mantienen al reiniciar la app y los usan la firma y la verificación. Spec: historias 25 y 83 a 90.

**Blocked by:** 07

**Status:** resolved

- [ ] `ISettingsStore` en Core, implementado en Windows.Common.
- [ ] Valores por defecto: carpeta Documentos\Firmados, sufijo "_firmado", tema Del sistema, recordar colocación activado, comprobar en línea activado, sello de tiempo activado y dirección vacía.
- [ ] La pantalla Ajustes en WinUI usa los textos del diseño de Windows, más los textos nuevos aprobados: "Añadir sello de tiempo", "Pide la hora exacta a un servicio de sellado. Solo se envía una huella del documento; el documento nunca sale de tu PC." y "Dirección del servicio de sellado".
- [ ] El tema se aplica al momento. El ejemplo "Contrato.pdf → Contrato_firmado.pdf" se actualiza con el sufijo. Están "Editar mi firma" (su pantalla llega en el ticket 12), la versión y "Volver a Firmar".
- [ ] Confirmar propone el nombre con el sufijo y la carpeta guardados. FirmarDocumento y VerificarDocumento leen los ajustes de sello de tiempo y de comprobación en línea.
- [ ] Pruebas S3: los valores por defecto, que persisten y que el sufijo llega a "Guardar como".

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: c1454a0 Fusiona ticket 09: ajustes en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
