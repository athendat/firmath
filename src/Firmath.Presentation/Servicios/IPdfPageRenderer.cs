// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>
/// Dibuja una página del PDF tal como se ve (con su CropBox y su rotación), con su color real y sobre papel blanco.
/// No forma parte del motor PDF: cada plataforma lo implementa con su visor (Windows.Data.Pdf, PdfRenderer).
/// </summary>
public interface IPdfPageRenderer
{
    /// <summary>Devuelve el PNG de la página <paramref name="pagina"/> (1..n) con <paramref name="anchoEnPixeles"/> de ancho.</summary>
    Task<byte[]> RenderizarPngAsync(string ruta, string? contrasenaPdf, int pagina, int anchoEnPixeles);
}

/// <summary>
/// El de una plataforma que todavía no muestra páginas: sin él no hay Colocar y, al abrir un PDF, se va directo a
/// Confirmar con una firma invisible. Cada plataforma registra el suyo encima.
/// </summary>
internal sealed class SinPaginas : IPdfPageRenderer
{
    public Task<byte[]> RenderizarPngAsync(string ruta, string? contrasenaPdf, int pagina, int anchoEnPixeles) =>
        Task.FromException<byte[]>(new NotSupportedException("Esta plataforma todavía no muestra páginas."));
}
