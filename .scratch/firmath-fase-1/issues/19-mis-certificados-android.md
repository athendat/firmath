# 19: Mis certificados en Android

**What to build:** En Android, el usuario puede recordar su certificado en el almacén seguro del teléfono, gestionarlo en Mis certificados y ver el aviso de "vence pronto", igual que en Windows. Spec: historias 9, 21 a 24 y 78 a 82; decisiones de MAUI.

**Blocked by:** 11, 18

**Status:** resolved

- [ ] `ICertificateStore` en MAUI guarda los bytes del `.p12` cifrados con AES-GCM, con la clave en Android Keystore. La contraseña nunca se guarda.
- [ ] Casilla "Recordar este certificado en este teléfono" con su texto del diseño.
- [ ] Pantalla Mis certificados con los textos del diseño móvil ("Guardados cifrados en el almacén seguro del teléfono…"), "Añadir", "Usar por defecto" y "Quitar".
- [ ] Etiqueta de la cabecera y aviso de "vence pronto" en la Mesa, con los mismos textos que en Windows ("Renuévalo").
- [ ] Comprobación manual: recordar, reiniciar la app y firmar con el certificado recordado.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 73efece Fusiona ticket 19: mis certificados en Android. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
