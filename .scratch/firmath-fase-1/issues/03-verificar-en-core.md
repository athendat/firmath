# 03: Verificar en Core

**What to build:** El núcleo de verificación completo, sin interfaz. Dado un PDF, devuelve cada firma con uno de los cuatro estados del glosario y sus datos técnicos. También abre y firma PDF cifrados y trata un PDF reparado como dañado. Mientras no exista la revocación real, la consulta devuelve "no comprobado". Spec: Core (VerificarDocumento), Infrastructure (anclas); ADR 0002 y ADR 0003.

**Blocked by:** 02

**Status:** resolved

- [ ] `IPdfEngine.Abrir` informa además de si el PDF está cifrado, si se reparó al abrirlo y de la lista de revisiones con el tipo de cada cambio: firma, sello de documento, DSS, metadatos u otro. Hay que deducirla en `MiPdfEngine`, porque miPDFlib no la ofrece.
- [ ] `IPdfEngine.LeerFirma(campo)` → ByteRange, bytes del CMS y SubFilter.
- [ ] Certificados de confianza cargados desde una carpeta de recursos (`src/Firmath.Infrastructure/Anclas/`, ya en la rama de integración, con README de huellas), para añadir intermedios sin cambiar código. La única **ancla** es la raíz nacional autofirmada «Autoridad de Certificación Servicio Central Cifrado». «Autoridad de Certificación de la Empresa XETID» y «Autoridad Certificadora XETID» (vencida, se conserva para firmas antiguas) son **intermedios** que cuelgan de ella: se usan para completar la cadena, no como anclas. No se usa el almacén del sistema.
- [ ] VerificarDocumento:
  1. Si el PDF se reparó al abrirlo → PDF dañado.
  2. Comprueba la integridad por su cuenta (ByteRange más CMS con `ISignatureVerifier`), sin fiarse del veredicto del motor.
  3. Construye la cadena solo con las anclas.
  4. Comprueba la vigencia a la hora del sello de tiempo o, si no hay, a la hora declarada.
  5. Consulta `IRevocationChecker`; por ahora, una implementación que devuelve "no comprobado".
  6. Solo permite que después de una firma se añadan firmas, sellos de documento o DSS. Cualquier otro cambio, incluidos los metadatos, es Documento modificado.
  7. Asigna el estado: Válida, No comprobada, Documento modificado o No válida.
- [ ] Se reconocen `adbe.pkcs7.detached` (como firma XETID) y los niveles B-B, B-T, B-LT y B-LTA, con algoritmo, huella, emisor, número de serie y hora (con o sin sello).
- [ ] PDF cifrado: se abre y se firma con la contraseña de usuario (AES-256, AES-128 y RC4). Sin contraseña o con una incorrecta, se devuelven sus errores.
- [ ] Pruebas:
  - S1:
    - cada estado;
    - metadatos cambiados después de firmar → Documento modificado;
    - un `/DSS` que no tapa otros cambios;
    - una raíz desconocida → No comprobada;
    - un certificado sin uso de firma → No válida;
    - un PDF truncado → dañado;
    - firmar y verificar un PDF cifrado.
  - S2: manipulación (byte dentro del ByteRange, relleno de `/Contents`, revisión añadida), tipos de cambio por revisión, DocMDP, PDF cifrado y PKCS#7.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: e0b82b6 Fusiona ticket 03: verificar en Core. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
