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
    public static double Solape(Rectangulo a, Rectangulo b) =>
        Math.Max(0, Math.Min(a.X + a.Ancho, b.X + b.Ancho) - Math.Max(a.X, b.X))
        * Math.Max(0, Math.Min(a.Y + a.Alto, b.Y + b.Alto) - Math.Max(a.Y, b.Y));
}
