// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;

using Firmath.Core.Firma;
using Firmath.Infrastructure.Imagenes;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Servicios;

using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.Graphics.Canvas.Text;

using Windows.Foundation;
using Windows.Graphics.DirectX;
using Windows.Storage.Streams;
using Windows.UI;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// <see cref="IAppearanceRenderer"/> con Win2D (InkCanvas no existe en WinUI estable): dibuja el trazo, el
/// texto o la imagen en tinta y, al lado, las líneas de datos, sobre fondo transparente y a 300 ppp.
/// Las medidas están en unidades de 1/96 de pulgada, como en el diseño de la vista previa.
/// </summary>
public sealed class RenderizadorDeApariencia : IAppearanceRenderer
{
    private const float Ppp = 300;
    private const float Margen = 8;
    private const float BloqueAncho = 150;
    private const float BloqueAlto = 56;
    private const float TamanoDeLinea = 11;
    private const float AltoDeLinea = 15;
    private const float AltoDelLogo = 20;

    // Papel real: tinta de la apariencia estampada en el PDF; igual con cualquier tema (#55).
    private static readonly Color Tinta = Color.FromArgb(0xFF, 0x1E, 0x2C, 0x6E);
    // Papel real: grafito de la apariencia estampada en el PDF (#55).
    private static readonly Color Grafito = Color.FromArgb(0xFF, 0x2A, 0x2A, 0x2E);
    // Papel real: pliegue de la apariencia estampada en el PDF (#55).
    private static readonly Color Pliegue = Color.FromArgb(0xFF, 0xE4, 0xDE, 0xD2);

    /// <inheritdoc />
    public async Task<byte[]> GenerarPngAsync(SolicitudDeApariencia solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        var dispositivo = CanvasDevice.GetSharedDevice();

        using var logo = solicitud.Logo is { Length: > 0 } ? await CargarAsync(dispositivo, solicitud.Logo).ConfigureAwait(false) : null;
        using var imagen = solicitud.Tipo == TipoDeApariencia.Imagen && solicitud.Imagen is { Length: > 0 }
            ? await TintaDesdeImagenAsync(dispositivo, solicitud.Imagen).ConfigureAwait(false)
            : null;

        var formatoLinea = new CanvasTextFormat { FontFamily = "Segoe UI", FontSize = TamanoDeLinea, WordWrapping = CanvasWordWrapping.NoWrap };
        var anchoDeTexto = 0f;
        foreach (var linea in solicitud.Lineas)
        {
            using var medida = new CanvasTextLayout(dispositivo, linea, formatoLinea, 400, AltoDeLinea);
            anchoDeTexto = Math.Max(anchoDeTexto, (float)medida.LayoutBounds.Width);
        }

        var logoAncho = logo is null ? 0 : (float)logo.Size.Width * AltoDelLogo / (float)logo.Size.Height;
        var columnaAncho = Math.Max(anchoDeTexto, logoAncho);
        var columnaAlto = (logo is null ? 0 : AltoDelLogo + 4) + (solicitud.Lineas.Count * AltoDeLinea);
        // Sin datos ni logo no hay columna a la derecha: la firma ocupa toda la apariencia, sin separador ni hueco reservado.
        var conLineas = solicitud.Lineas.Count > 0;
        var hayColumna = conLineas || logo is not null;
        var columnaX = Margen + BloqueAncho + 12;
        var contenidoX = columnaX + (conLineas ? 13 : 0); // separador (1) y hueco (12) solo si hay líneas
        var ancho = hayColumna ? contenidoX + columnaAncho + Margen : Margen + BloqueAncho + Margen;
        var alto = Math.Max(BloqueAlto + (2 * Margen), columnaAlto + (2 * Margen));

        using var destino = new CanvasRenderTarget(dispositivo, ancho, alto, Ppp);
        using (var sesion = destino.CreateDrawingSession())
        {
            // Color fijo: transparente; el fondo de la apariencia no es papel.
            sesion.Clear(Color.FromArgb(0, 0, 0, 0));
            sesion.Antialiasing = CanvasAntialiasing.Antialiased;
            var bloque = new Rect(Margen, (alto - BloqueAlto) / 2, BloqueAncho, BloqueAlto);

            switch (solicitud.Tipo)
            {
                case TipoDeApariencia.Trazo:
                    DibujarTrazo(dispositivo, sesion, solicitud.Trazos, bloque);
                    break;
                case TipoDeApariencia.Texto:
                    DibujarTexto(dispositivo, sesion, solicitud.Texto, solicitud.Estilo, bloque);
                    break;
                default:
                    if (imagen is not null)
                    {
                        DibujarImagen(sesion, imagen, bloque);
                    }

                    break;
            }

            // Separador, logo y líneas de datos a su derecha. Sin datos ni logo, no se dibuja ni separador ni texto.
            if (hayColumna)
            {
                var altoColumna = Math.Min(alto - (2 * Margen), Math.Max(columnaAlto, BloqueAlto));
                var arriba = (alto - altoColumna) / 2;
                if (conLineas)
                {
                    sesion.DrawLine(columnaX, arriba, columnaX, arriba + altoColumna, Pliegue, 1);
                }

                var y = (alto - columnaAlto) / 2;
                if (logo is not null)
                {
                    sesion.DrawImage(logo, new Rect(contenidoX, y, logoAncho, AltoDelLogo));
                    y += AltoDelLogo + 4;
                }

                foreach (var linea in solicitud.Lineas)
                {
                    sesion.DrawText(linea, contenidoX, y, Grafito, formatoLinea);
                    y += AltoDeLinea;
                }
            }
        }

        using var flujo = new InMemoryRandomAccessStream();
        await destino.SaveAsync(flujo, CanvasBitmapFileFormat.Png).AsTask().ConfigureAwait(false);
        var bytes = new byte[flujo.Size];
        flujo.Seek(0);
        using (var lector = new DataReader(flujo))
        {
            await lector.LoadAsync((uint)flujo.Size).AsTask().ConfigureAwait(false);
            lector.ReadBytes(bytes);
        }

        // Win2D no deja escrita la resolución: se añade para que "300 ppp" conste en el propio PNG.
        return ResolucionDePng.Fijar(bytes, (int)Ppp);
    }

    private static void DibujarTrazo(
        CanvasDevice dispositivo, CanvasDrawingSession sesion, IReadOnlyList<IReadOnlyList<PuntoDeTrazo>> trazos, Rect bloque)
    {
        var puntos = trazos.SelectMany(t => t).ToArray();
        if (puntos.Length == 0)
        {
            return;
        }

        double minX = puntos.Min(p => p.X), maxX = puntos.Max(p => p.X);
        double minY = puntos.Min(p => p.Y), maxY = puntos.Max(p => p.Y);
        var ancho = Math.Max(maxX - minX, 1);
        var alto = Math.Max(maxY - minY, 1);
        var escala = Math.Min((bloque.Width - 4) / ancho, (bloque.Height - 4) / alto);
        var origenX = bloque.X + ((bloque.Width - (ancho * escala)) / 2);
        var origenY = bloque.Y + ((bloque.Height - (alto * escala)) / 2);
        Vector2 Mapear(PuntoDeTrazo p) => new((float)(origenX + ((p.X - minX) * escala)), (float)(origenY + ((p.Y - minY) * escala)));

        var grosor = (float)Math.Clamp(2.6 * escala, 1.3, 2.6);
        var estilo = new CanvasStrokeStyle { StartCap = CanvasCapStyle.Round, EndCap = CanvasCapStyle.Round, LineJoin = CanvasLineJoin.Round };
        foreach (var trazo in trazos.Where(t => t.Count > 0))
        {
            var p = trazo.Select(Mapear).ToArray();
            if (p.Length == 1)
            {
                sesion.FillCircle(p[0], grosor / 2, Tinta);
                continue;
            }

            // Curva suave: cada punto es el control de una cuadrática hasta el punto medio con el siguiente.
            using var constructor = new CanvasPathBuilder(dispositivo);
            constructor.BeginFigure(p[0]);
            for (var i = 1; i < p.Length - 1; i++)
            {
                constructor.AddQuadraticBezier(p[i], (p[i] + p[i + 1]) / 2);
            }

            constructor.AddLine(p[^1]);
            constructor.EndFigure(CanvasFigureLoop.Open);
            using var geometria = CanvasGeometry.CreatePath(constructor);
            sesion.DrawGeometry(geometria, Tinta, grosor, estilo);
        }
    }

    private static void DibujarTexto(CanvasDevice dispositivo, CanvasDrawingSession sesion, string texto, EstiloDeLetra estilo, Rect bloque)
    {
        var tamano = 30f;
        var formato = new CanvasTextFormat
        {
            FontFamily = FuenteDe(estilo),
            FontSize = tamano,
            WordWrapping = CanvasWordWrapping.NoWrap,
            HorizontalAlignment = CanvasHorizontalAlignment.Center,
            VerticalAlignment = CanvasVerticalAlignment.Center,
        };
        using (var medida = new CanvasTextLayout(dispositivo, texto, formato, 2000, 100))
        {
            if (medida.LayoutBounds.Width > bloque.Width)
            {
                formato.FontSize = (float)(tamano * bloque.Width / medida.LayoutBounds.Width);
            }
        }

        sesion.DrawText(texto, bloque, Tinta, formato);
    }

    private static string FuenteDe(EstiloDeLetra estilo) => estilo switch
    {
        EstiloDeLetra.NothingYouCouldDo => "ms-appx:///Assets/Fuentes/NothingYouCouldDo.ttf#Nothing You Could Do",
        EstiloDeLetra.ReenieBeanie => "ms-appx:///Assets/Fuentes/ReenieBeanie.ttf#Reenie Beanie",
        _ => "ms-appx:///Assets/Fuentes/Caveat-Regular.ttf#Caveat",
    };

    private static void DibujarImagen(CanvasDrawingSession sesion, CanvasBitmap imagen, Rect bloque)
    {
        var escala = Math.Min(bloque.Width / imagen.Size.Width, bloque.Height / imagen.Size.Height);
        var ancho = imagen.Size.Width * escala;
        var alto = imagen.Size.Height * escala;
        var destino = new Rect(bloque.X + ((bloque.Width - ancho) / 2), bloque.Y + ((bloque.Height - alto) / 2), ancho, alto);
        sesion.DrawImage(imagen, destino, new Rect(0, 0, imagen.Size.Width, imagen.Size.Height), 1, CanvasImageInterpolation.HighQualityCubic);
    }

    private static async Task<CanvasBitmap> CargarAsync(CanvasDevice dispositivo, byte[] bytes)
    {
        using var flujo = new InMemoryRandomAccessStream();
        await flujo.WriteAsync(bytes.AsBuffer()).AsTask().ConfigureAwait(false);
        flujo.Seek(0);
        return await CanvasBitmap.LoadAsync(dispositivo, flujo).AsTask().ConfigureAwait(false);
    }

    /// <summary>
    /// De una foto o un escaneo sobre papel blanco, deja solo el trazo: lo claro pasa a transparente y el trazo conserva
    /// su color real (<see cref="SignatureImageInk"/>, #105).
    /// </summary>
    private static async Task<CanvasBitmap> TintaDesdeImagenAsync(CanvasDevice dispositivo, byte[] bytes)
    {
        using var origen = await CargarAsync(dispositivo, bytes).ConfigureAwait(false);
        var pixeles = origen.GetPixelBytes();
        for (var i = 0; i + 3 < pixeles.Length; i += 4)
        {
            // Píxeles premultiplicados (B, G, R, A): se despremultiplican, se calcula la opacidad y se premultiplican de nuevo.
            var a = pixeles[i + 3];
            var b = Despremultiplicar(pixeles[i], a);
            var g = Despremultiplicar(pixeles[i + 1], a);
            var r = Despremultiplicar(pixeles[i + 2], a);
            var alfa = SignatureImageInk.Alpha(r, g, b, a);
            pixeles[i] = (byte)Math.Round(b * alfa / 255.0);
            pixeles[i + 1] = (byte)Math.Round(g * alfa / 255.0);
            pixeles[i + 2] = (byte)Math.Round(r * alfa / 255.0);
            pixeles[i + 3] = (byte)alfa;
        }

        return CanvasBitmap.CreateFromBytes(
            dispositivo, pixeles, (int)origen.SizeInPixels.Width, (int)origen.SizeInPixels.Height,
            DirectXPixelFormat.B8G8R8A8UIntNormalized, origen.Dpi);
    }

    private static byte Despremultiplicar(byte canal, byte alfa) =>
        alfa == 0 ? (byte)0 : (byte)Math.Min(255, (int)Math.Round(canal * 255.0 / alfa));
}
