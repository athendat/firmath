# Motor PDF intercambiable, con las reglas de FIRMATH en Core

Separamos el motor PDF de las reglas del producto. El puerto `IPdfEngine` solo informa de hechos (páginas y su geometría, campos de firma, DocMDP, cifrado, si el archivo se reparó al abrirlo, y qué tipo de cambio hubo en cada revisión) y ejecuta operaciones de bajo nivel: leer el ByteRange y el CMS de una firma, y firmar con el hash, el rectángulo, el PNG y los callbacks de firma externa y de sello de tiempo que le pasan. Todas las decisiones están en los casos de uso de Core, que no sabe qué biblioteca hay debajo:

- elegir el hash según la clave;
- comprobar la vigencia y el uso del certificado;
- impedir firmar con DocMDP P=1 o encima de otra firma;
- decidir qué cambios se permiten después de una firma;
- tratar como dañado un PDF reparado que ya tiene firmas (y, al verificar, cualquier PDF reparado), y pedir al motor que reescriba completo el reparado sin firmas al firmarlo (cambio del 27-nov-2026, abajo);
- comprobar el CMS por su cuenta y calcular el estado de cada firma.

En la demo de ComiteCelimar el contrato existía, pero las reglas y los textos vivían dentro del adaptador de iText y la lectura de la estructura no tenía contrato. Por eso cambiar de biblioteca obligaba a reescribirlo todo.

## Consequences

- Cada motor tiene su propio proyecto: `Firmath.Pdf.MiPdf` (el que se usa, ADR 0001) y `Firmath.Pdf.IText` (respaldo, portado de la demo, no se incluye en las apps). El motor se elige al compilar, con `services.AddFirmathPdf<TMotor>()`. No hay interruptor en ejecución.
- `tests/Firmath.Pdf.Contract.Tests` es una sola batería abstracta que se ejecuta contra cada motor. Un motor nuevo solo es válido si la supera.
- Firmath.Infrastructure se queda con lo que no depende del motor: CMS, PKCS#12, OCSP/CRL y TSA, con BouncyCastle.

## Cambio: el PDF reparado sin firmas se firma (27-nov-2026)

Decisión del usuario. Antes, todo PDF que el motor tenía que reparar al abrirlo era «PDF dañado». Un PDF impreso desde Chrome (Skia/PDF) trae en su xref una entrada en uso con desplazamiento 0 para un objeto que no existe; iText reconstruye la xref y FIRMATH decía «PDF dañado» al abrir un documento corriente. Ahora:

- **Reparado y sin firmas**: se abre, se coloca y se firma. Core pide al motor `ReescribirSiEstaReparado`: el motor escribe el documento completo y limpio (reescritura, no revisión incremental) y le añade la firma. El original no se toca, como siempre. La comprobación posterior no exige que el firmado empiece con los bytes del original, pero sigue exigiendo que se abra sin reparar, con el campo firmado, cubriendo todo el archivo y con el CMS íntegro.
- **Reparado y con firmas**: sigue siendo «PDF dañado» al abrirlo y al firmarlo. Repararlo podría ocultar o romper las firmas anteriores.
- **Verificar no cambia**: un PDF reparado sigue siendo «PDF dañado». Un reparado sin firmas podría decir «sin firmas», pero un PDF firmado y truncado puede parecer un PDF sin firmas, así que se mantiene la regla más segura.

Saber si un reparado tiene firmas lo decide Core (`PdfReparado`), sin fiarse solo del motor: tras reparar, las revisiones quedan vacías e iText puede perder el formulario de un PDF truncado. Cuenta como firmado si hay un campo firmado, una certificación DocMDP, una revisión de firma o sello, o un `/ByteRange` en los bytes del archivo (lo lleva todo diccionario de firma o sello). Si el archivo no se puede leer, cuenta como firmado. Un `/ByteRange` que aparezca por casualidad hace rechazar un PDF sin firmas: es el error seguro.

Lo que ofrece cada motor (batería de contrato):

- **iText**: con la opción, si el original se repara (xref reconstruida o archivo truncado), firma con `PdfSigner` sin modo incremental a partir de la estructura reconstruida. Sin la opción, un reparado falla con `FalloPdf.Danado`.
- **miPDFlib**: la opción se traduce en `RepairDamagedDocument`: guarda el documento completo y después añade la firma como revisión incremental. La propia biblioteca se niega si el documento ya tiene firmas. El PDF de Chrome no lo considera reparado (tolera la entrada rota) y lo firma incremental, como cualquier PDF sano.
- Con la opción y un original sano, los dos firman incremental como siempre.
