// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Pdf;

/// <summary>
/// Regla del PDF reparado (ADR 0003, decisión del 27-nov-2026): un PDF que el motor tuvo que reparar al abrirlo se puede
/// firmar si todavía no tiene ninguna firma (el motor lo reescribe completo y limpio al firmar); si ya tiene firmas es un
/// PDF dañado, porque repararlo podría ocultar o romper las firmas anteriores.
/// </summary>
internal static class PdfReparado
{
    /// <summary>Un PDF sano, o reparado y sin ninguna firma.</summary>
    public static bool SePuedeFirmar(DocumentoPdf documento, string ruta) => !documento.Reparado || !TieneFirmas(documento, ruta);

    /// <summary>
    /// Tras reparar, el motor puede no ver todo (iText puede perder el formulario de un PDF truncado y las revisiones
    /// quedan vacías). Se buscan firmas por todas las vías: campos firmados, una certificación DocMDP, revisiones de firma
    /// y, en los bytes del archivo, un <c>/ByteRange</c> (obligatorio en todo diccionario de firma o sello). Si el archivo
    /// no se puede leer, se supone que tiene firmas: en caso de duda, dañado.
    /// </summary>
    private static bool TieneFirmas(DocumentoPdf documento, string ruta) =>
        documento.CamposDeFirma.Any(c => c.Firmado)
        || documento.DocMdp != NivelDocMdp.SinCertificacion
        || documento.Revisiones.Any(r => r.Tipo is TipoDeRevision.Firma or TipoDeRevision.SelloDeDocumento)
        || ArchivoConByteRange(ruta);

    private static bool ArchivoConByteRange(string ruta)
    {
        try
        {
            return File.ReadAllBytes(ruta).AsSpan().IndexOf("/ByteRange"u8) >= 0;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }
}
