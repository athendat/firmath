// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ventana;

/// <summary>
/// Conversión entre píxeles y DIP de un monitor. Se ancla en el origen físico del monitor (<paramref name="OrigenX"/>,
/// <paramref name="OrigenY"/>, en píxeles) para que los monitores de distinta escala no se solapen en DIP.
/// </summary>
public sealed record MonitorEnDip(double OrigenX, double OrigenY, double Escala)
{
    /// <summary>Pasa un rectángulo de píxeles a DIP: <c>X = ox + (x - ox) / s</c>, y lo mismo para Y; ancho y alto, <c>/ s</c>.</summary>
    public Rectangulo ADip(Rectangulo px) => new(
        OrigenX + (px.X - OrigenX) / Escala,
        OrigenY + (px.Y - OrigenY) / Escala,
        px.Ancho / Escala,
        px.Alto / Escala);

    /// <summary>Pasa un rectángulo de DIP a píxeles: <c>x = ox + (X - ox) * s</c>, y lo mismo para Y; ancho y alto, <c>* s</c>.</summary>
    public Rectangulo APixeles(Rectangulo dip) => new(
        OrigenX + (dip.X - OrigenX) * Escala,
        OrigenY + (dip.Y - OrigenY) * Escala,
        dip.Ancho * Escala,
        dip.Alto * Escala);

    /// <summary>Área (en DIP) en que se solapan dos rectángulos; 0 si no se tocan por dentro.</summary>
    public static double Solape(Rectangulo a, Rectangulo b)
    {
        ArgumentNullException.ThrowIfNull(a);
        var (ancho, alto) = a.SolapeCon(b);
        return ancho * alto;
    }
}
