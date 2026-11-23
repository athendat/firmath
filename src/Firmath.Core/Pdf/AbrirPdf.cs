// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Pdf;

/// <summary>Resultado de abrir un PDF: con <see cref="Fallo"/> null, se abrió bien.</summary>
public sealed record ResultadoDeApertura(FalloPdf? Fallo)
{
    /// <summary>El documento tal como lo leyó el motor; null si no se pudo abrir. Con un PDF reparado hay documento y <see cref="Fallo"/> es «dañado».</summary>
    public DocumentoPdf? Documento { get; init; }
}

/// <summary>
/// Caso de uso AbrirPdf: abre el PDF que el usuario eligió y dice por qué no se puede, sin textos de interfaz.
/// Un PDF que el motor tuvo que reparar cuenta como dañado: no se firma ni se verifica.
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
            return new ResultadoDeApertura(documento.Reparado ? FalloPdf.Danado : null) { Documento = documento };
        }
        catch (PdfEngineException ex)
        {
            return new(ex.Fallo);
        }
    }
}
