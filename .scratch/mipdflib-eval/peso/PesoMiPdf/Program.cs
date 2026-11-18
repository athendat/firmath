// App mínima para medir el peso publicado de miPDFlib (firma + verificación).
var r = MiPdf.Signatures.PdfSignatureValidator.Validate(MiPdf.PdfDocument.Create().ToArray());
Console.WriteLine($"miPDFlib OK, firmas={r.Count}, firmar con {nameof(MiPdf.Signatures.PdfSigner.SignFile)}");
