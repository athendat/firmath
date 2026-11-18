namespace Firmath.Presentation.Confirmar;

/// <summary>
/// El PDF que se va a firmar, con la contraseña de apertura si la tiene. La contraseña solo viaja en memoria
/// hasta Confirmar: no se guarda.
/// </summary>
public sealed record PdfParaFirmar(string Ruta, string? ContrasenaPdf = null);
