namespace Firmath.Presentation.Ventana;

/// <summary>Un rectángulo en píxeles independientes del DPI (DIP).</summary>
public sealed record Rectangulo(double X, double Y, double Ancho, double Alto);

/// <summary>
/// Cómo quedó la ventana al cerrarla: maximizada, o con su tamaño y posición (<paramref name="Rectangulo"/>, en DIP).
/// </summary>
public sealed record EstadoDeVentana(bool Maximizada, Rectangulo? Rectangulo);

/// <summary>Qué hacer con la ventana al abrir: maximizarla o ponerla en <see cref="Rectangulo"/>.</summary>
public sealed record PlanDeVentana(bool Maximizada, Rectangulo? Rectangulo)
{
    /// <summary>Lo que se ve de la ventana, como mínimo, para que el usuario pueda agarrarla.</summary>
    private const double AnchoVisibleMinimo = 100;
    private const double AltoVisibleMinimo = 50;

    /// <summary>
    /// Sin estado guardado, o con un rectángulo que ya no cae en ningún monitor visible (<paramref name="monitores"/>, áreas
    /// de trabajo en DIP), abre maximizada; si no, como se guardó.
    /// </summary>
    public static PlanDeVentana Decidir(EstadoDeVentana? guardado, IReadOnlyList<Rectangulo> monitores)
    {
        ArgumentNullException.ThrowIfNull(monitores);
        if (guardado is { Maximizada: false, Rectangulo: { } r } && monitores.Any(m => SeSolapa(r, m)))
        {
            return new PlanDeVentana(false, r);
        }

        return new PlanDeVentana(true, null);
    }

    private static bool SeSolapa(Rectangulo a, Rectangulo b) =>
        Math.Min(a.X + a.Ancho, b.X + b.Ancho) - Math.Max(a.X, b.X) >= AnchoVisibleMinimo
        && Math.Min(a.Y + a.Alto, b.Y + b.Alto) - Math.Max(a.Y, b.Y) >= AltoVisibleMinimo;
}
