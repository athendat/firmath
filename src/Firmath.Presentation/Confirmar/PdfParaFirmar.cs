using Firmath.Core.Pdf;

namespace Firmath.Presentation.Confirmar;

/// <summary>
/// El PDF que se va a firmar, con la contraseña de apertura si la tiene. La contraseña solo viaja en memoria
/// hasta Confirmar: no se guarda.
/// </summary>
public sealed record PdfParaFirmar(string Ruta, string? ContrasenaPdf = null)
{
    /// <summary>Dónde va la apariencia, elegida en Colocar; null para una firma invisible.</summary>
    public Colocacion? Colocacion { get; init; }
}
