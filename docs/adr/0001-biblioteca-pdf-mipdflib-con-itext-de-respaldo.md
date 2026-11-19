---
status: accepted
---

# Biblioteca PDF: miPDFlib, con iText como respaldo

Para leer, firmar de forma incremental, verificar y mostrar PDF usamos **miPDFlib** (Apache-2.0) detrás de los puertos de Core (`IPdfSigner`, `ISignatureVerifier`, `IPdfPageRenderer`). Si no supera las pruebas de firma y verificación heredadas de la demo de ComiteCelimar (verificador independiente, pruebas de manipulación, segunda firma que conserva la primera), volvemos a lo que la demo ya tiene funcionando con **iText 9.8** (`PdfPadesSigner`). La licencia no es un criterio en esta decisión, por indicación del responsable del producto. Si las dos funcionan, gana miPDFlib por pesar menos.

## Considered Options

- **PDFsharp 6**: descartada. No hace actualización incremental (la segunda firma rompe la primera) y no produce PAdES.
- **iTextSharp.LGPLv2.Core**: descartada. El código es de 2009 y arrastra SkiaSharp.
- **Escritor incremental propio**: descartado por coste, de 8 a 14 semanas según la investigación.

## Evaluación (18-nov-2026)

miPDFlib 1.4.0 y 1.5.0 superan las 35 pruebas portadas de la demo, en net10.0 y en net11.0 (`.scratch/mipdflib-eval/RESULTADO.md`). Publicada pesa 1,7 MB, frente a 11,4 MB de iText. Se queda miPDFlib. FIRMATH debe cubrir por su cuenta cuatro cosas que la biblioteca no hace:

- Elegir el algoritmo de hash según la clave.
- Considerar «Documento modificado» cualquier cambio posterior a la firma que no sea otra firma, un sello de tiempo de documento o un `/DSS`, incluidos los cambios de metadatos.
- Impedir firmar si el documento tiene DocMDP P=1.
- Tratar `WasRepaired` como «PDF dañado».

## Consequences

- miPDFlib es muy nueva y tiene un solo autor. Su código debe poder copiarse dentro de la solución si deja de mantenerse.
- Ningún tipo de miPDFlib ni de iText puede salir de su proyecto de motor. Así, el cambio de una a otra no toca Core, Presentation ni las apps (ADR 0003).

## Cambio a iText (19-nov-2026)

**Problema.** Adobe Acrobat muestra «Error during signature verification. Adobe Acrobat error. Expected a dict object.» en los PDF firmados por FIRMATH con miPDFlib 1.5.0. Los firmados con iText 9.8, el de la demo de ComiteCelimar, se validan bien en Acrobat. OpenSSL y pyHanko consideran íntegra y válida la firma de miPDFlib, así que el fallo está en cómo miPDFlib escribe la actualización incremental. Frente a la de iText sobre el mismo tipo de documento (etiquetado, linealizado y ya firmado con Adobe):

- el `/Index` de su flujo xref no incluye el objeto 0;
- deja un objeto de flujo FlateDecode vacío (Length 0) sin referenciar;
- modifica el StructTreeRoot y el ParentTree y añade un StructElem `/Form`;
- conserva el mismo segundo `/ID`.

**Decisión.** iText 9.8 es el motor por defecto de las apps de Windows y Android (`AddFirmath<ITextPdfEngine>()`). miPDFlib queda como alternativa: su proyecto y sus pruebas siguen en la solución, y la batería de contrato se ejecuta contra los dos motores. Volver a miPDFlib es cambiar una línea por app cuando corrija esos puntos.

**Consecuencias.**

- Las apps pesan unos 10 MB más (11,4 MB de iText frente a 1,7 MB de miPDFlib).
- iText 9 se publica con licencia AGPL (o comercial). Se anota para que conste; como dice esta decisión, la licencia no es un criterio, por indicación del responsable del producto.
- Al firmar el acta real (linealizada y ya firmada con Adobe) salieron dos ajustes en `Firmath.Pdf.IText`: la cabecera linealizada (`startxref 0`) ya no se cuenta como revisión, y el XMP que iText regenera al firmar no hace que la firma anterior pase a «Documento modificado».
- El resto de la regla se mantiene: ningún tipo de iText ni de BouncyCastle sale de `Firmath.Pdf.IText` (ADR 0003).
