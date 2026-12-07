// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.CrearFirma;

/// <summary>
/// De una foto o un escaneo de la firma sobre papel, deja solo el trazo: lo claro pasa a transparente y lo oscuro se
/// queda opaco, con su color real (#105; antes se pintaba de azul tinta). Lo usan los dos renderizadores de apariencia
/// (Windows y Android), para que la firma desde imagen se vea igual en los dos.
/// </summary>
public static class SignatureImageInk
{
    // Más claro que esto es papel (transparente); 75 niveles más oscuro ya es trazo opaco.
    private const double Paper = 235;
    private const double Ramp = 75;

    /// <summary>La opacidad (0–255) de un píxel según su claridad y su propia transparencia.</summary>
    public static int Alpha(byte r, byte g, byte b, byte a)
    {
        var light = (0.299 * r) + (0.587 * g) + (0.114 * b);
        var ink = Math.Clamp((Paper - light) / Ramp, 0, 1) * (a / 255.0);
        return (int)Math.Round(255 * ink);
    }

    /// <summary>El píxel resultante, sin premultiplicar: el mismo color con la opacidad de <see cref="Alpha"/>.</summary>
    public static (byte R, byte G, byte B, byte A) Pixel(byte r, byte g, byte b, byte a) =>
        (r, g, b, (byte)Alpha(r, g, b, a));
}
