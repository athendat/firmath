using Firmath.Core.Pdf;

namespace Firmath.Pdf.IText;

/// <summary>Motor PDF basado en iText 9.8 (ADR 0001, respaldo). Ningún tipo de iText aparece en su superficie pública (ADR 0003).</summary>
public sealed class ITextPdfEngine : IPdfEngine
{
    public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) => throw new NotImplementedException();

    public FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null) => throw new NotImplementedException();

    public ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion) => throw new NotImplementedException();
}
