// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Pdf;

/// <summary>Resultado de abrir un PDF: con <see cref="Fallo"/> null, se abrió bien.</summary>
public sealed record ResultadoDeApertura(FalloPdf? Fallo)
{
    /// <summary>El documento tal como lo leyó el motor; null si no se pudo abrir. Con un PDF reparado que ya tiene firmas hay documento y <see cref="Fallo"/> es «dañado».</summary>
    public DocumentoPdf? Documento { get; init; }
}

/// <summary>
/// Caso de uso AbrirPdf: abre el PDF que el usuario eligió y dice por qué no se puede, sin textos de interfaz.
/// Un PDF que el motor tuvo que reparar se abre si no tiene ninguna firma (al firmarlo se reescribe completo); si ya
/// tiene firmas cuenta como dañado (ADR 0003, <see cref="PdfReparado"/>).
/// </summary>
public sealed class AbrirPdf(IPdfEngine motor)
{
    /// <param name="ruta">El PDF.</param>
    /// <param name="contrasenaPdf">La contraseña de apertura, si el usuario la escribió.</param>
    public ResultadoDeApertura Ejecutar(string ruta, string? contrasenaPdf)
    {
        try
        {
            var documento = motor.Abrir(ruta, contrasenaPdf);
            return new ResultadoDeApertura(PdfReparado.SePuedeFirmar(documento, ruta) ? null : FalloPdf.Danado) { Documento = documento };
        }
        catch (PdfEngineException ex)
        {
            return new(ex.Fallo);
        }
    }
}
