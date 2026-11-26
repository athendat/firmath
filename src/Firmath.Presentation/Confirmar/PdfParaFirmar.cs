// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;

namespace Firmath.Presentation.Confirmar;

/// <summary>
/// El PDF que se va a firmar, con la contraseña de apertura si la tiene (una cadena vacía cuenta como «sin
/// contraseña»: queda en null). La contraseña solo viaja en memoria hasta Confirmar: no se guarda.
/// </summary>
public sealed record PdfParaFirmar
{
    private readonly string? _contrasenaPdf;

    public PdfParaFirmar(string ruta, string? contrasenaPdf = null)
    {
        Ruta = ruta;
        ContrasenaPdf = contrasenaPdf;
    }

    public string Ruta { get; init; }

    public string? ContrasenaPdf
    {
        get => _contrasenaPdf;
        init => _contrasenaPdf = string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>Dónde va la apariencia, elegida en Colocar; null para una firma invisible.</summary>
    public Colocacion? Colocacion { get; init; }

    /// <summary>El PDF que llega como parámetro de navegación: un <see cref="PdfParaFirmar"/> o solo su ruta.</summary>
    /// <exception cref="ArgumentException">Cualquier otro parámetro.</exception>
    public static PdfParaFirmar Desde(object? parametro) => parametro switch
    {
        PdfParaFirmar pdf => pdf,
        string ruta => new PdfParaFirmar(ruta),
        _ => throw new ArgumentException("Se esperaba el PDF a firmar (un PdfParaFirmar o su ruta).", nameof(parametro)),
    };
}
