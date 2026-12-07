// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Graphics;
using Android.Media;

using Firmath.App.Maui.Temas;
using Firmath.Core.Firma;
using Firmath.Infrastructure.Imagenes;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Servicios;

using Microsoft.Maui.Platform;

using AndroidApp = Android.App.Application;
using Color = Android.Graphics.Color;
using Paint = Android.Graphics.Paint;
using Path = Android.Graphics.Path;
using PointF = Android.Graphics.PointF;
using RectF = Android.Graphics.RectF;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IAppearanceRenderer"/> con Android.Graphics: dibuja el trazo, el texto o la imagen en tinta y, al lado,
/// las líneas de datos, sobre fondo transparente y a 300 ppp. Las medidas están en unidades de 1/96 de pulgada,
/// las mismas que usa Windows (y la vista previa del diseño), de modo que la apariencia sale igual en los dos.
/// </summary>
public sealed class RenderizadorDeAparienciaEnAndroid : IAppearanceRenderer
{
    private const float Ppp = 300;
    private const float Margen = 8;
    private const float BloqueAncho = 150;
    private const float BloqueAlto = 56;
    private const float TamanoDeLinea = 11;
    private const float AltoDeLinea = 15;
    private const float AltoDelLogo = 20;

    /// <summary>Lo más grande que se decodifica una foto: el bloque mide unos 470 px a 300 ppp.</summary>
    private const int LadoMaximoDeFoto = 1800;

    // Lo que se estampa en el PDF es papel real: la tinta, el grafito y el pliegue son los de Papel, con independencia del tema.
    private static readonly Color Tinta = Tokens.ColorClaro("tinta").ToPlatform();
    private static readonly Color Grafito = Tokens.ColorClaro("grafito").ToPlatform();
    private static readonly Color Pliegue = Tokens.ColorClaro("pliegue").ToPlatform();

    private static readonly Dictionary<string, Typeface> Letras = [];

    /// <inheritdoc />
    public Task<byte[]> GenerarPngAsync(SolicitudDeApariencia solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        return Task.Run(() => Generar(solicitud));
    }

    private static byte[] Generar(SolicitudDeApariencia solicitud)
    {
        using var logo = solicitud.Logo is { Length: > 0 } ? Decodificar(solicitud.Logo) : null;
        using var imagen = solicitud.Tipo == TipoDeApariencia.Imagen && solicitud.Imagen is { Length: > 0 }
            ? TintaDesdeImagen(solicitud.Imagen)
            : null;

        using var pincelDeLinea = new Paint(PaintFlags.AntiAlias) { TextSize = TamanoDeLinea, Color = Grafito };
        var anchoDeTexto = solicitud.Lineas.Count == 0 ? 0f : solicitud.Lineas.Max(l => pincelDeLinea.MeasureText(l));
        var logoAncho = logo is null ? 0 : logo.Width * AltoDelLogo / logo.Height;
        var columnaAncho = Math.Max(anchoDeTexto, logoAncho);
        var columnaAlto = (logo is null ? 0 : AltoDelLogo + 4) + (solicitud.Lineas.Count * AltoDeLinea);
        // Sin datos ni logo no hay columna a la derecha: la firma ocupa toda la apariencia, sin separador ni hueco reservado.
        var conLineas = solicitud.Lineas.Count > 0;
        var hayColumna = conLineas || logo is not null;
        var columnaX = Margen + BloqueAncho + 12;
        var contenidoX = columnaX + (conLineas ? 13 : 0); // separador (1) y hueco (12) solo si hay líneas
        var ancho = hayColumna ? contenidoX + columnaAncho + Margen : Margen + BloqueAncho + Margen;
        var alto = Math.Max(BloqueAlto + (2 * Margen), columnaAlto + (2 * Margen));

        var escala = Ppp / 96f;
        using var mapa = Bitmap.CreateBitmap(
            (int)Math.Ceiling(ancho * escala), (int)Math.Ceiling(alto * escala), Bitmap.Config.Argb8888!)!;
        using (var lienzo = new Canvas(mapa))
        {
            lienzo.Scale(escala, escala);
            var bloque = new RectF(Margen, (alto - BloqueAlto) / 2, Margen + BloqueAncho, ((alto - BloqueAlto) / 2) + BloqueAlto);

            switch (solicitud.Tipo)
            {
                case TipoDeApariencia.Trazo:
                    DibujarTrazo(lienzo, solicitud.Trazos, bloque);
                    break;
                case TipoDeApariencia.Texto:
                    DibujarTexto(lienzo, solicitud.Texto, solicitud.Estilo, bloque);
                    break;
                default:
                    if (imagen is not null)
                    {
                        DibujarImagen(lienzo, imagen, bloque);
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
                    using var pincelDeSeparador = new Paint { Color = Pliegue, StrokeWidth = 1 };
                    lienzo.DrawLine(columnaX, arriba, columnaX, arriba + altoColumna, pincelDeSeparador);
                }

                var y = (alto - columnaAlto) / 2;
                if (logo is not null)
                {
                    using var pincelDeLogo = new Paint(PaintFlags.AntiAlias | PaintFlags.FilterBitmap);
                    lienzo.DrawBitmap(logo, null, new RectF(contenidoX, y, contenidoX + logoAncho, y + AltoDelLogo), pincelDeLogo);
                    y += AltoDelLogo + 4;
                }

                foreach (var linea in solicitud.Lineas)
                {
                    // El texto se dibuja desde la línea base: el ascenso de la letra queda dentro de su fila.
                    lienzo.DrawText(linea, contenidoX, y + TamanoDeLinea, pincelDeLinea);
                    y += AltoDeLinea;
                }
            }
        }

        using var flujo = new MemoryStream();
        mapa.Compress(Bitmap.CompressFormat.Png!, 100, flujo);

        // Android no deja escrita la resolución: se añade para que «300 ppp» conste en el propio PNG.
        return ResolucionDePng.Fijar(flujo.ToArray(), (int)Ppp);
    }

    private static void DibujarTrazo(Canvas lienzo, IReadOnlyList<IReadOnlyList<PuntoDeTrazo>> trazos, RectF bloque)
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
        var escala = Math.Min((bloque.Width() - 4) / ancho, (bloque.Height() - 4) / alto);
        var origenX = bloque.Left + ((bloque.Width() - (ancho * escala)) / 2);
        var origenY = bloque.Top + ((bloque.Height() - (alto * escala)) / 2);
        PointF Mapear(PuntoDeTrazo p) => new((float)(origenX + ((p.X - minX) * escala)), (float)(origenY + ((p.Y - minY) * escala)));

        var grosor = (float)Math.Clamp(2.6 * escala, 1.3, 2.6);
        using var pincel = new Paint(PaintFlags.AntiAlias)
        {
            Color = Tinta,
            StrokeWidth = grosor,
            StrokeCap = Paint.Cap.Round,
            StrokeJoin = Paint.Join.Round,
        };
        foreach (var trazo in trazos.Where(t => t.Count > 0))
        {
            var p = trazo.Select(Mapear).ToArray();
            if (p.Length == 1)
            {
                pincel.SetStyle(Paint.Style.Fill);
                lienzo.DrawCircle(p[0].X, p[0].Y, grosor / 2, pincel);
                continue;
            }

            // Curva suave: cada punto es el control de una cuadrática hasta el punto medio con el siguiente.
            using var camino = new Path();
            camino.MoveTo(p[0].X, p[0].Y);
            for (var i = 1; i < p.Length - 1; i++)
            {
                camino.QuadTo(p[i].X, p[i].Y, (p[i].X + p[i + 1].X) / 2, (p[i].Y + p[i + 1].Y) / 2);
            }

            camino.LineTo(p[^1].X, p[^1].Y);
            pincel.SetStyle(Paint.Style.Stroke);
            lienzo.DrawPath(camino, pincel);
        }
    }

    private static void DibujarTexto(Canvas lienzo, string texto, EstiloDeLetra estilo, RectF bloque)
    {
        const float Tamano = 30;
        using var pincel = new Paint(PaintFlags.AntiAlias)
        {
            Color = Tinta,
            TextSize = Tamano,
            TextAlign = Paint.Align.Center,
        };
        pincel.SetTypeface(LetraDe(estilo));
        var medida = pincel.MeasureText(texto);
        if (medida > bloque.Width())
        {
            pincel.TextSize = Tamano * bloque.Width() / medida;
        }

        // Centrado vertical sobre el ascenso y el descenso de la letra.
        var metricas = pincel.GetFontMetrics()!;
        var linea = bloque.CenterY() - ((metricas.Ascent + metricas.Descent) / 2);
        lienzo.DrawText(texto, bloque.CenterX(), linea, pincel);
    }

    private static Typeface LetraDe(EstiloDeLetra estilo)
    {
        var archivo = estilo switch
        {
            EstiloDeLetra.NothingYouCouldDo => "NothingYouCouldDo.ttf",
            EstiloDeLetra.ReenieBeanie => "ReenieBeanie.ttf",
            _ => "Caveat-Regular.ttf",
        };
        lock (Letras)
        {
            if (!Letras.TryGetValue(archivo, out var letra))
            {
                // Las fuentes de MAUI están en los assets con su nombre de archivo.
                letra = Typeface.CreateFromAsset(AndroidApp.Context.Assets, archivo) ?? Typeface.Default!;
                Letras[archivo] = letra;
            }

            return letra;
        }
    }

    private static void DibujarImagen(Canvas lienzo, Bitmap imagen, RectF bloque)
    {
        var escala = Math.Min(bloque.Width() / imagen.Width, bloque.Height() / imagen.Height);
        var ancho = imagen.Width * escala;
        var alto = imagen.Height * escala;
        var destino = new RectF(
            bloque.Left + ((bloque.Width() - ancho) / 2), bloque.Top + ((bloque.Height() - alto) / 2),
            bloque.Left + ((bloque.Width() - ancho) / 2) + ancho, bloque.Top + ((bloque.Height() - alto) / 2) + alto);
        using var pincel = new Paint(PaintFlags.AntiAlias | PaintFlags.FilterBitmap);
        lienzo.DrawBitmap(imagen, null, destino, pincel);
    }

    /// <summary>Decodifica un PNG o JPG sin pasarse de <see cref="LadoMaximoDeFoto"/> y con su orientación EXIF aplicada.</summary>
    private static Bitmap? Decodificar(byte[] bytes)
    {
        var limites = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length, limites);
        var muestreo = 1;
        while (Math.Max(limites.OutWidth, limites.OutHeight) / muestreo > LadoMaximoDeFoto)
        {
            muestreo *= 2;
        }

        var opciones = new BitmapFactory.Options { InSampleSize = muestreo };
        var mapa = BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length, opciones);
        if (mapa is null)
        {
            return null;
        }

        var giro = GiroExif(bytes);
        if (giro == 0)
        {
            return mapa;
        }

        using var matriz = new Matrix();
        matriz.PostRotate(giro);
        var girado = Bitmap.CreateBitmap(mapa, 0, 0, mapa.Width, mapa.Height, matriz, true);
        mapa.Dispose();
        return girado;
    }

    private static int GiroExif(byte[] bytes)
    {
        // Solo los JPG de la cámara traen orientación EXIF.
        if (bytes.Length < 3 || bytes[0] != 0xFF || bytes[1] != 0xD8)
        {
            return 0;
        }

        try
        {
            using var flujo = new MemoryStream(bytes);
            using var exif = new ExifInterface(flujo);
            return exif.GetAttributeInt(ExifInterface.TagOrientation, 1) switch
            {
                6 => 90,
                3 => 180,
                8 => 270,
                _ => 0,
            };
        }
        catch (Exception ex) when (ex is IOException or Java.Lang.Exception)
        {
            return 0;
        }
    }

    /// <summary>
    /// De una foto o un escaneo sobre papel blanco, deja solo el trazo: lo claro pasa a transparente y el trazo conserva
    /// su color real (<see cref="SignatureImageInk"/>, #105).
    /// </summary>
    private static Bitmap? TintaDesdeImagen(byte[] bytes)
    {
        using var origen = Decodificar(bytes);
        if (origen is null)
        {
            return null;
        }

        var ancho = origen.Width;
        var alto = origen.Height;
        var pixeles = new int[ancho * alto];
        origen.GetPixels(pixeles, 0, ancho, 0, 0, ancho, alto);
        for (var i = 0; i < pixeles.Length; i++)
        {
            // ARGB sin premultiplicar: el color se queda y solo cambia la opacidad.
            var p = pixeles[i];
            var r = (byte)((p >> 16) & 0xFF);
            var g = (byte)((p >> 8) & 0xFF);
            var b = (byte)(p & 0xFF);
            var alfa = SignatureImageInk.Alpha(r, g, b, (byte)((p >> 24) & 0xFF));
            pixeles[i] = (alfa << 24) | (r << 16) | (g << 8) | b;
        }

        var destino = Bitmap.CreateBitmap(ancho, alto, Bitmap.Config.Argb8888!)!;
        destino.SetPixels(pixeles, 0, ancho, 0, 0, ancho, alto);
        return destino;
    }
}
