// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>Un visor de páginas falso: devuelve un PNG reconocible por página y recuerda qué se le pidió.</summary>
internal sealed class RenderizadorDePaginasSimulado : IPdfPageRenderer
{
    public List<(string Ruta, string? Contrasena, int Pagina, int Ancho)> Peticiones { get; } = [];

    public bool Falla { get; set; }

    public static byte[] PngDe(int pagina, int ancho) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, (byte)pagina, (byte)(ancho % 256)];

    public Task<byte[]> RenderizarPngAsync(string ruta, string? contrasenaPdf, int pagina, int anchoEnPixeles)
    {
        Peticiones.Add((ruta, contrasenaPdf, pagina, anchoEnPixeles));
        return Falla
            ? Task.FromException<byte[]>(new InvalidOperationException("El visor no abre este PDF"))
            : Task.FromResult(PngDe(pagina, anchoEnPixeles));
    }
}
