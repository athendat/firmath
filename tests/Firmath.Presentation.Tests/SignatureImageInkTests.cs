// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.CrearFirma;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 unit de <see cref="SignatureImageInk"/> (#105): de una foto o un escaneo, el papel claro pasa a transparente y el
/// trazo conserva su color real (antes se pintaba todo de azul tinta).
/// </summary>
public sealed class SignatureImageInkTests
{
    [Fact]
    public void White_paper_becomes_fully_transparent()
    {
        Assert.Equal(0, SignatureImageInk.Alpha(255, 255, 255, 255));
        Assert.Equal(0, SignatureImageInk.Alpha(240, 238, 230, 255));
    }

    [Fact]
    public void A_dark_stroke_stays_fully_opaque()
    {
        Assert.Equal(255, SignatureImageInk.Alpha(0, 0, 0, 255));
        Assert.Equal(255, SignatureImageInk.Alpha(20, 30, 120, 255));
    }

    [Fact]
    public void A_light_grey_edge_is_partly_transparent_and_keeps_the_source_transparency()
    {
        Assert.Equal(119, SignatureImageInk.Alpha(200, 200, 200, 255));
        Assert.Equal(60, SignatureImageInk.Alpha(200, 200, 200, 128));
    }

    [Fact]
    public void The_stroke_keeps_its_own_color()
    {
        // Un trazo de bolígrafo azul sigue azul, no pasa al azul tinta de FIRMATH.
        Assert.Equal((20, 60, 200, 255), SignatureImageInk.Pixel(20, 60, 200, 255));
        Assert.Equal((10, 10, 10, 255), SignatureImageInk.Pixel(10, 10, 10, 255));
        Assert.Equal((250, 250, 250, 0), SignatureImageInk.Pixel(250, 250, 250, 255));
    }
}
