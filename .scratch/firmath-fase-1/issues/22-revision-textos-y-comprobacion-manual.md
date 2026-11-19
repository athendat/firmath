# 22: Revisión de textos y lista de comprobación manual

**What to build:** Antes de dar la fase 1 por terminada, se comprueba pantalla por pantalla que FIRMATH dice exactamente lo que dicen los diseños, que se maneja bien con el teclado y en los dos temas, y que el firmado es aceptado por lectores externos. Spec: Testing Decisions (comprobación manual) y Further Notes.

**Blocked by:** 01–21

**Status:** ready-for-human

- [ ] Los textos de los .resx coinciden con los artefactos de móvil y de Windows, con las correcciones aprobadas ("Renuévalo", el aviso de la Mesa con un certificado o con varios, sin "Firmar desde Compartir") y los textos nuevos aprobados. Sin "llave privada", "hash" ni "PKCS" fuera de Detalles técnicos.
- [ ] Ningún error se muestra en una ventana emergente.
- [ ] Windows: todo se opera con teclado y el anillo de foco es visible. Se revisa a 1280×800, a 1024×640 y con escalado al 100, 125 y 150 %. Mica en Windows 11 y papel liso en Windows 10.
- [ ] Los dos temas en las dos apps. Con reducción de movimiento activada, no hay animaciones.
- [ ] El firmado se abre en Adobe Reader y en Foxit, y su firma aparece como íntegra.
- [ ] Firma real con el certificado XETID del desarrollador, solo a mano y con una variable de entorno, como en la demo. El certificado nunca se copia al repositorio.
- [ ] Se dejan anotados como pendientes externos: los intermedios de Softel, Tecnomática, Segurmática y DATYS; una TSA cubana; OCSP/CRL de las autoridades; PDF/A y B-LT.

## Comments

- 2026-11-19: Parte automática fusionada en firmath-fase-1 (0543ff4 Fusiona ticket 22: revisión de textos y lista de comprobación manual). Quedan las comprobaciones manuales de docs/comprobacion-manual-fase-1.md y la aprobación de los textos que no están en los diseños.
