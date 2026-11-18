namespace Firmath.Core.Pdf;

/// <summary>
/// Puerto del motor PDF (ADR 0003). Solo informa de hechos y ejecuta operaciones
/// de bajo nivel; las decisiones de FIRMATH viven en los casos de uso de Core.
/// Los fallos se comunican con <see cref="PdfEngineException"/>.
/// </summary>
public interface IPdfEngine
{
    /// <summary>Lee la estructura del PDF: páginas con su geometría, campos de firma y nivel DocMDP.</summary>
    DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null);

    /// <summary>
    /// Escribe en <see cref="PeticionDeFirmaPdf.RutaDestino"/> el original con una revisión incremental que contiene
    /// la firma. El CMS lo construye el llamador mediante <see cref="PeticionDeFirmaPdf.FirmarCms"/>.
    /// </summary>
    ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion);
}
