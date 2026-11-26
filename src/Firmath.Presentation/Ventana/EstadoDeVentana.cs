// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ventana;

/// <summary>Un rectángulo en píxeles independientes del DPI (DIP).</summary>
public sealed record Rectangulo(double X, double Y, double Ancho, double Alto)
{
    /// <summary>Ancho y alto de la parte en que este rectángulo se solapa con <paramref name="otro"/>; 0 en lo que no se tocan.</summary>
    public (double Ancho, double Alto) SolapeCon(Rectangulo otro)
    {
        ArgumentNullException.ThrowIfNull(otro);
        return (
            Math.Max(0, Math.Min(X + Ancho, otro.X + otro.Ancho) - Math.Max(X, otro.X)),
            Math.Max(0, Math.Min(Y + Alto, otro.Y + otro.Alto) - Math.Max(Y, otro.Y)));
    }
}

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
        a.SolapeCon(b) is { Ancho: >= AnchoVisibleMinimo, Alto: >= AltoVisibleMinimo };
}
