# FIRMATH

Firma digital de documentos PDF con certificados de las autoridades de certificación cubanas, sin conexión y sin que el documento salga del equipo. También verifica las firmas de documentos recibidos.

## Firmar

**Firma**:
La firma digital que el certificado añade al documento; es lo que tiene validez legal.
_Avoid_: firma digital (redundante), signature

**Apariencia**:
Cómo se ve una firma en la página: el trazo, el nombre escrito o la imagen, más los datos que la acompañan (nombre, fecha y hora, lugar, motivo, logo). No tiene validez por sí sola.
_Avoid_: firma visible, sello, imagen de firma

**Trazo**:
El dibujo de la firma hecho a mano (dedo, ratón o lápiz) que forma parte de una apariencia.
_Avoid_: rúbrica, garabato

**Colocación**:
La página y el rectángulo donde va la apariencia de una firma.
_Avoid_: posición, ubicación, campo de firma

**Firma invisible**:
Una firma sin colocación: el documento queda firmado pero no se ve nada en la página.
_Avoid_: firma oculta

**Sello de tiempo**:
La hora garantizada que un servicio de sellado añade a una firma. Sin él, la hora de la firma es la que declara el equipo del firmante. Al verificar, la hora del sello solo cuenta si el sello está íntegro y el servicio de sellado es de una autoridad de confianza; si no, se usa la hora declarada.
_Avoid_: timestamp, marca de tiempo

**Original**:
El PDF que el usuario abrió para firmar. Nunca se modifica.

**Firmado**:
La copia nueva del original que contiene la firma añadida.
_Avoid_: documento de salida, resultado

## Certificados

**Certificado**:
El archivo .p12/.pfx emitido por una autoridad de certificación cubana que identifica al titular y permite firmar.
_Avoid_: llave, token, credencial

**Titular**:
La persona natural o jurídica a quien pertenece un certificado.
_Avoid_: dueño, sujeto

**Autoridad de certificación**:
Entidad que emite certificados: Softel, Tecnomática, Segurmática, XETID o DATYS.
_Avoid_: CA, emisor (salvo en detalles técnicos)

**Certificado recordado**:
Un certificado que el usuario decidió guardar, cifrado, en el equipo. Su contraseña nunca se guarda.

**Certificado predeterminado**:
El certificado recordado que se usa por defecto al firmar.

**Vence pronto**:
Estado de un certificado vigente al que le quedan pocos días de validez.

## Verificar

**Estado de firma**:
El veredicto sobre una firma de un documento: Válida, No comprobada, Documento modificado o No válida.

**Válida**:
La firma corresponde al documento sin cambios, su certificado era válido al firmar, es de una autoridad de confianza y no está revocado.

**No comprobada**:
La firma está íntegra pero no se pudo confirmar el certificado: no se pudo consultar la revocación o la autoridad no es de confianza. Nunca se presenta como válida.

**Documento modificado**:
El documento cambió después de firmarse; esa firma ya no lo respalda.

**No válida**:
La firma está íntegra pero su certificado estaba revocado, vencido en la fecha de la firma o no permite firmar documentos.

## Interfaz

**Tema**:
Los colores y materiales de la interfaz de FIRMATH. Nunca cambia cómo se ve el documento, que siempre muestra sus colores reales.
_Avoid_: apariencia (es la de la firma), modo, skin

**Papel**:
El tema claro propio de FIRMATH, con la paleta de papel y tinta.
_Avoid_: tema claro, modo claro

**Papel nocturno**:
El tema oscuro propio de FIRMATH, con la paleta de papel y tinta para trabajar de noche.
_Avoid_: tema oscuro, modo oscuro

**Como Windows**:
El tema que adopta el aspecto nativo de Windows: sus colores, su color de acento y sus materiales, claro u oscuro según el sistema. Conserva la tipografía de FIRMATH.
_Avoid_: del sistema, modo del sistema, automático
