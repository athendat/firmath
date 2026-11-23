// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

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

        // La hoja: papel blanco y, encima, la página tal como la dibujó el visor.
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
            canvas.FillColor = Translucido(Colors.Green, 0.12f);
            canvas.StrokeColor = Recurso("sello-valido", Colors.Green);
            canvas.StrokeSize = 1.5f * dp;
            canvas.FillRectangle((float)firma.X, (float)firma.Y, (float)firma.Ancho, (float)firma.Alto);
            canvas.DrawRectangle((float)firma.X, (float)firma.Y, (float)firma.Ancho, (float)firma.Alto);
            canvas.FontColor = Recurso("sello-valido", Colors.Green);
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
            var borde = Recurso(ViewModel.EncimaDeOtraFirma ? "lacre" : "tinta", Colors.Navy);
            canvas.FillColor = Translucido(Recurso("tinta-lavada", Colors.LightSteelBlue), 0.55f);
            canvas.FillRectangle(x, y, w, h);
            if (_apariencia is not null)
            {
                canvas.DrawImage(_apariencia, x, y, w, h);
            }

            canvas.StrokeColor = borde;
            canvas.StrokeSize = 1.5f * dp;
            canvas.DrawRectangle(x, y, w, h);

            // Las cuatro esquinas, para cambiar el tamaño.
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

    // El color del tema (cambia en modo noche).
    private static Color Recurso(string clave, Color porDefecto) =>
        Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is Color color ? color : porDefecto;
}
