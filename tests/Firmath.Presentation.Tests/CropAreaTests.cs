// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.CrearFirma;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 unit de <see cref="CropArea"/> (#105): el recuadro del recorte, en fracciones de la imagen, se mueve y cambia de
/// tamaño sin salirse de ella ni hacerse más pequeño que el mínimo.
/// </summary>
public sealed class CropAreaTests
{
    [Fact]
    public void The_initial_area_leaves_a_margin_around_the_image()
    {
        var area = CropArea.Initial;

        Assert.Equal(new CropArea(0.1, 0.1, 0.9, 0.9), area);
    }

    [Fact]
    public void Moving_keeps_the_size_and_stops_at_the_edges()
    {
        var area = new CropArea(0.2, 0.2, 0.6, 0.5);

        Assert.Equal(new CropArea(0.3, 0.1, 0.7, 0.4), area.Move(0.1, -0.1));
        Assert.Equal(new CropArea(0.6, 0.0, 1.0, 0.3), area.Move(0.9, -0.9));
        Assert.Equal(new CropArea(0.0, 0.7, 0.4, 1.0), area.Move(-0.9, 0.9));
    }

    [Fact]
    public void Dragging_a_corner_resizes_from_that_corner_only()
    {
        var area = new CropArea(0.2, 0.2, 0.6, 0.5);

        Assert.Equal(new CropArea(0.1, 0.15, 0.6, 0.5), area.DragCorner(CropCorner.TopLeft, -0.1, -0.05));
        Assert.Equal(new CropArea(0.2, 0.2, 0.8, 0.7), area.DragCorner(CropCorner.BottomRight, 0.2, 0.2));
        Assert.Equal(new CropArea(0.2, 0.1, 0.7, 0.5), area.DragCorner(CropCorner.TopRight, 0.1, -0.1));
        Assert.Equal(new CropArea(0.0, 0.2, 0.6, 1.0), area.DragCorner(CropCorner.BottomLeft, -0.5, 0.9));
    }

    [Fact]
    public void A_corner_cannot_make_the_area_smaller_than_the_minimum()
    {
        var area = new CropArea(0.2, 0.2, 0.6, 0.5);

        var shrunk = area.DragCorner(CropCorner.BottomRight, -0.9, -0.9);

        Assert.Equal(new CropArea(0.2, 0.2, 0.2 + CropArea.MinimumSize, 0.2 + CropArea.MinimumSize), shrunk);
    }

    [Fact]
    public void The_pixel_rectangle_rounds_inside_the_image()
    {
        var area = new CropArea(0.1, 0.25, 0.9, 0.75);

        Assert.Equal((100, 250, 800, 500), area.ToPixels(1000, 1000));
        Assert.Equal((0, 0, 3, 2), new CropArea(0, 0, 1, 1).ToPixels(3, 2));
    }
}
