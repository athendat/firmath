// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.CrearFirma;

/// <summary>Una esquina del recuadro de recorte.</summary>
public enum CropCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>
/// El recuadro de la pantalla Recortar (#105), en fracciones de la imagen (0 a 1) para no depender de su tamaño en
/// pantalla. Se mueve y cambia de tamaño sin salirse de la imagen ni bajar de <see cref="MinimumSize"/>. Los valores se
/// redondean a 6 decimales para que dos recuadros iguales lo sean también en la comparación.
/// </summary>
public sealed record CropArea(double Left, double Top, double Right, double Bottom)
{
    /// <summary>El lado mínimo del recuadro, en fracción de la imagen.</summary>
    public const double MinimumSize = 0.05;

    /// <summary>El recuadro al abrir Recortar: toda la imagen menos un margen.</summary>
    public static CropArea Initial { get; } = new(0.1, 0.1, 0.9, 0.9);

    /// <summary>Ancho del recuadro, en fracción de la imagen.</summary>
    public double Width => Right - Left;

    /// <summary>Alto del recuadro, en fracción de la imagen.</summary>
    public double Height => Bottom - Top;

    /// <summary>Desplaza el recuadro sin cambiar su tamaño; se detiene en los bordes de la imagen.</summary>
    public CropArea Move(double dx, double dy)
    {
        var left = Math.Clamp(Left + dx, 0, 1 - Width);
        var top = Math.Clamp(Top + dy, 0, 1 - Height);
        return Rounded(left, top, left + Width, top + Height);
    }

    /// <summary>Arrastra una esquina: cambia solo los dos lados que la forman, dentro de la imagen y sin bajar del mínimo.</summary>
    public CropArea DragCorner(CropCorner corner, double dx, double dy)
    {
        var (left, top, right, bottom) = (Left, Top, Right, Bottom);
        if (corner is CropCorner.TopLeft or CropCorner.BottomLeft)
        {
            left = Math.Clamp(Left + dx, 0, Right - MinimumSize);
        }
        else
        {
            right = Math.Clamp(Right + dx, Left + MinimumSize, 1);
        }

        if (corner is CropCorner.TopLeft or CropCorner.TopRight)
        {
            top = Math.Clamp(Top + dy, 0, Bottom - MinimumSize);
        }
        else
        {
            bottom = Math.Clamp(Bottom + dy, Top + MinimumSize, 1);
        }

        return Rounded(left, top, right, bottom);
    }

    /// <summary>El recuadro en píxeles de una imagen de ese tamaño: (x, y, ancho, alto), siempre dentro de ella.</summary>
    public (int X, int Y, int Width, int Height) ToPixels(int imageWidth, int imageHeight)
    {
        var x = Math.Clamp((int)Math.Round(Left * imageWidth), 0, imageWidth - 1);
        var y = Math.Clamp((int)Math.Round(Top * imageHeight), 0, imageHeight - 1);
        var right = Math.Clamp((int)Math.Round(Right * imageWidth), x + 1, imageWidth);
        var bottom = Math.Clamp((int)Math.Round(Bottom * imageHeight), y + 1, imageHeight);
        return (x, y, right - x, bottom - y);
    }

    private static CropArea Rounded(double left, double top, double right, double bottom) =>
        new(Math.Round(left, 6), Math.Round(top, 6), Math.Round(right, 6), Math.Round(bottom, 6));
}
