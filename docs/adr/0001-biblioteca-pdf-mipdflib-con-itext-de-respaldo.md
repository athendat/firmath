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
