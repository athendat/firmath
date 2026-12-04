// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Temas;
using Firmath.Presentation.Colocar;

using Microsoft.Maui.Graphics.Platform;

using IImage = Microsoft.Maui.Graphics.IImage;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// La hoja de Colocar: pinta la página, las firmas que ya tiene y el recuadro de la apariencia (con sus esquinas),
/// aplicando el zoom y el desplazamiento de <see cref="VisorDeColocar"/>. Todas las medidas del ViewModel van en puntos de
/// la página; aquí se convierten a dp con el visor. Los dedos los recoge <see cref="GestosDeHoja"/>.
/// </summary>
public sealed class HojaDeColocar : IDrawable, IDisposable
{
    /// <summary>Radio de las esquinas del recuadro, en dp (también es lo que se tolera al tocarlas).</summary>
    public const float RadioDeEsquina = 8;

    private IImage? _pagina;
    private IImage? _apariencia;

    public HojaDeColocar(ColocarViewModel viewModel, VisorDeColocar visor)
    {
        ViewModel = viewModel;
        Visor = visor;
        CargarPagina();
        CargarApariencia();
    }

    public ColocarViewModel ViewModel { get; }

    public VisorDeColocar Visor { get; }

    /// <summary>La página visible cambió de imagen.</summary>
    public void CargarPagina()
    {
        _pagina?.Dispose();
        _pagina = Decodificar(ViewModel.ImagenDePagina);
    }

    /// <summary>La apariencia guardada cambió.</summary>
    public void CargarApariencia()
    {
        _apariencia?.Dispose();
        _apariencia = Decodificar(ViewModel.AparienciaPng);
    }

    public void Dispose()
    {
        _pagina?.Dispose();
        _apariencia?.Dispose();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        var ancho = (float)ViewModel.AnchoDePagina;
        var alto = (float)ViewModel.AltoDePagina;
        if (ancho <= 0 || alto <= 0)
        {
            return;
        }

        var escala = (float)Visor.Escala;
        canvas.SaveState();
        canvas.Translate((float)Visor.OrigenX, (float)Visor.OrigenY);
        canvas.Scale(escala, escala);

        // Papel real: la hoja es blanca, como el papel del PDF, y encima va la página tal como la dibujó el visor.
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(0, 0, ancho, alto);
        if (_pagina is not null)
        {
            canvas.DrawImage(_pagina, 0, 0, ancho, alto);
        }

        // Los grosores y los textos van en dp: se dividen por la escala para que no crezcan con el zoom.
        var dp = 1 / escala;
        foreach (var firma in ViewModel.FirmasExistentes)
        {
            canvas.FillColor = Translucido(Tokens.ColorClaro("sello-valido"), 0.12f);
            canvas.StrokeColor = Tokens.ColorClaro("sello-valido");
            canvas.StrokeSize = 1.5f * dp;
            canvas.FillRectangle((float)firma.X, (float)firma.Y, (float)firma.Ancho, (float)firma.Alto);
            canvas.DrawRectangle((float)firma.X, (float)firma.Y, (float)firma.Ancho, (float)firma.Alto);
            canvas.FontColor = Tokens.ColorClaro("sello-valido");
            canvas.FontSize = 11 * dp;
            canvas.DrawString(
                firma.Etiqueta, (float)firma.X + (4 * dp), (float)firma.Y + (3 * dp), (float)firma.Ancho - (8 * dp), 16 * dp,
                HorizontalAlignment.Left, VerticalAlignment.Top);
        }

        if (ViewModel.RecuadroVisible)
        {
            var x = (float)ViewModel.RecuadroX;
            var y = (float)ViewModel.RecuadroY;
            var w = (float)ViewModel.RecuadroAncho;
            var h = (float)ViewModel.RecuadroAlto;
            var borde = Tokens.ColorClaro(ViewModel.EncimaDeOtraFirma ? "lacre" : "tinta");
            canvas.FillColor = Translucido(Tokens.ColorClaro("tinta-lavada"), 0.55f);
            canvas.FillRectangle(x, y, w, h);
            if (_apariencia is not null)
            {
                canvas.DrawImage(_apariencia, x, y, w, h);
            }

            canvas.StrokeColor = borde;
            canvas.StrokeSize = 1.5f * dp;
            canvas.DrawRectangle(x, y, w, h);

            // Papel real: el tirador es blanco sobre la hoja. Las cuatro esquinas, para cambiar el tamaño.
            canvas.FillColor = Colors.White;
            foreach (var (cx, cy) in new[] { (x, y), (x + w, y), (x, y + h), (x + w, y + h) })
            {
                canvas.FillCircle(cx, cy, RadioDeEsquina * dp);
                canvas.DrawCircle(cx, cy, RadioDeEsquina * dp);
            }
        }

        canvas.RestoreState();
    }

    private static IImage? Decodificar(byte[]? png)
    {
        if (png is not { Length: > 0 })
        {
            return null;
        }

        try
        {
            using var flujo = new MemoryStream(png);
            return PlatformImage.FromStream(flujo);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
        {
            return null;
        }
    }

    private static Color Translucido(Color color, float opacidad) => color.WithAlpha(opacidad);
}
