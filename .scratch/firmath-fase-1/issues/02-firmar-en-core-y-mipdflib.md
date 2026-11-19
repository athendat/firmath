# 02: Firmar en Core y miPDFlib

**What to build:** El núcleo de firma completo, sin interfaz y verificable con pruebas. A partir de un PDF y un `.p12` se obtiene un firmado PAdES B-B incremental, con firma invisible o con la apariencia (un PNG) en una colocación. Se aplican todas las reglas de FIRMATH al firmar. Spec: Implementation Decisions (Motor PDF, Core, Infrastructure); ADR 0001 y ADR 0003.

**Blocked by:** 01

**Status:** resolved

- [ ] Puerto `IPdfEngine` en Core (operaciones para firmar):
  - `Abrir(ruta, contraseñaPdf?)` → páginas y su geometría (MediaBox, CropBox y rotación), campos de firma con página y rectángulo, y nivel DocMDP.
  - `Firmar(petición)` → la petición lleva el hash ya elegido, la página y el rectángulo (o nada si es invisible), el PNG de la apariencia y el callback de firma externa. Deja preparado el callback opcional de sello de tiempo, que se usa en el ticket 04.
- [ ] `MiPdfEngine` (miPDFlib 1.5.0) implementa esa parte del contrato con revisión incremental. Ningún tipo de miPDFlib sale de su proyecto.
- [ ] Infrastructure:
  - lectura de PKCS#12 con la clave solo en memoria;
  - CMS `ETSI.CAdES.detached` con `signing-certificate-v2`, sin `signing-time`, que incluye los intermedios del `.p12`.
- [ ] ImportarCertificado (en memoria): rechaza los certificados sin `digitalSignature` ni `nonRepudiation`, los vencidos y las contraseñas incorrectas. Deduce persona natural o jurídica con la heurística de la demo.
- [ ] ColocarFirma: convierte las coordenadas con CropBox y rotación (geometría portada de la demo), rechaza el solapamiento con campos existentes y bloquea si hay DocMDP P=1.
- [ ] FirmarDocumento:
  1. comprueba la vigencia y el uso del certificado;
  2. elige el hash según la clave: SHA-256 para RSA y P-256, SHA-384 para P-384, SHA-512 para P-521;
  3. escribe en un temporal, comprueba la integridad del resultado y lo renombra;
  4. añade «(n)» si el nombre ya existe.
  
  El original nunca cambia.
- [ ] Core devuelve resultados y errores como enums y datos, sin textos de interfaz.
- [ ] Pruebas:
  - S1, con PDF y certificados autofirmados RSA 2048, P-256 y P-384 generados en la prueba:
    - el hash correcto para cada clave;
    - el original intacto y el firmado empieza con sus mismos bytes;
    - el «(n)»;
    - la firma visible en una página con CropBox distinto y en una girada 90°;
    - el solapamiento rechazado y el bloqueo por DocMDP;
    - el rechazo por uso de firma, por vencimiento y por contraseña.
  - S2: el inicio de la batería abstracta de contrato, con firma incremental visible e invisible, segunda firma que conserva la primera, campos existentes con página y rectángulo, y el verificador independiente del ByteRange y del CMS portado de la demo, ejecutada contra `MiPdfEngine`.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 2bb68a5 Fusiona ticket 02: firmar en Core y miPDFlib. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
