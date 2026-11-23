// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.CrearFirma;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// Pinta los trazos del ViewModel sobre el lienzo de Crear mi firma. Los puntos están en las unidades del lienzo del
/// ViewModel (480 × 240); aquí se escalan al tamaño que tenga la vista. El trazo sale suave: cada punto es el control de
/// una cuadrática hasta el punto medio con el siguiente, como en el PNG final.
/// </summary>
public sealed class LienzoDeFirma : IDrawable
{
    private const float Grosor = 2.6f;

    /// <summary>El ViewModel con los trazos; null antes de recibirlo.</summary>
    public CrearFirmaViewModel? ViewModel { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        if (ViewModel is null || dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
        {
            return;
        }

        var ex = (float)(dirtyRect.Width / CrearFirmaViewModel.AnchoDelLienzo);
        var ey = (float)(dirtyRect.Height / CrearFirmaViewModel.AltoDelLienzo);
        var tinta = Tinta();
        canvas.StrokeColor = tinta;
        canvas.StrokeSize = Grosor;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.FillColor = tinta;

        foreach (var trazo in ViewModel.Trazos.ToArray())
        {
            if (trazo.Count == 0)
            {
                continue;
            }

            if (trazo.Count == 1)
            {
                canvas.FillCircle((float)trazo[0].X * ex, (float)trazo[0].Y * ey, Grosor / 2);
                continue;
            }

            var camino = new PathF();
            camino.MoveTo((float)trazo[0].X * ex, (float)trazo[0].Y * ey);
            for (var i = 1; i < trazo.Count - 1; i++)
            {
                var control = new PointF((float)trazo[i].X * ex, (float)trazo[i].Y * ey);
                var medio = new PointF(
                    (float)(trazo[i].X + trazo[i + 1].X) / 2 * ex, (float)(trazo[i].Y + trazo[i + 1].Y) / 2 * ey);
                camino.QuadTo(control, medio);
            }

            camino.LineTo((float)trazo[^1].X * ex, (float)trazo[^1].Y * ey);
            canvas.DrawPath(camino);
        }
    }

    // El color de tinta del tema (cambia en modo noche).
    private static Color Tinta() =>
        Application.Current?.Resources.TryGetValue("tinta", out var valor) == true && valor is Color color ? color : Colors.Black;
}
