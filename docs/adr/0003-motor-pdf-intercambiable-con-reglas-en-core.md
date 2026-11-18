# Motor PDF intercambiable, con las reglas de FIRMATH en Core

Separamos el motor PDF de las reglas del producto. El puerto `IPdfEngine` solo informa de hechos (páginas y su geometría, campos de firma, DocMDP, cifrado, si el archivo se reparó al abrirlo, y qué tipo de cambio hubo en cada revisión) y ejecuta operaciones de bajo nivel: leer el ByteRange y el CMS de una firma, y firmar con el hash, el rectángulo, el PNG y los callbacks de firma externa y de sello de tiempo que le pasan. Todas las decisiones están en los casos de uso de Core, que no sabe qué biblioteca hay debajo:

- elegir el hash según la clave;
- comprobar la vigencia y el uso del certificado;
- impedir firmar con DocMDP P=1 o encima de otra firma;
- decidir qué cambios se permiten después de una firma;
- tratar un PDF reparado como dañado;
- comprobar el CMS por su cuenta y calcular el estado de cada firma.

En la demo de ComiteCelimar el contrato existía, pero las reglas y los textos vivían dentro del adaptador de iText y la lectura de la estructura no tenía contrato. Por eso cambiar de biblioteca obligaba a reescribirlo todo.

## Consequences

- Cada motor tiene su propio proyecto: `Firmath.Pdf.MiPdf` (el que se usa, ADR 0001) y `Firmath.Pdf.IText` (respaldo, portado de la demo, no se incluye en las apps). El motor se elige al compilar, con `services.AddFirmathPdf<TMotor>()`. No hay interruptor en ejecución.
- `tests/Firmath.Pdf.Contract.Tests` es una sola batería abstracta que se ejecuta contra cada motor. Un motor nuevo solo es válido si la supera.
- Firmath.Infrastructure se queda con lo que no depende del motor: CMS, PKCS#12, OCSP/CRL y TSA, con BouncyCastle.
