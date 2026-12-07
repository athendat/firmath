// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Graphics;
using Android.Media;

using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Servicios;

using Path = System.IO.Path;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IImageCropper"/> de Android (#105): prepara la foto derecha (orientación EXIF leída del archivo, que es lo
/// que guarda la cámara de Samsung) y de un tamaño manejable, y la recorta a PNG. Trabaja en
/// <c>cache/recorte</c>, que se borra al arrancar con las demás copias.
/// </summary>
public sealed class AndroidImageCropper : IImageCropper
{
    // Lado mayor de la imagen que se muestra en Recortar y del recorte: de sobra para una firma.
    private const int PreparedLongSide = 2000;
    private const int CroppedLongSide = 1200;

    /// <summary>La carpeta de trabajo; la limpia <see cref="ArchivosRecibidos.LimpiarCopias"/> al arrancar.</summary>
    internal static string Folder => Path.Combine(FileSystem.CacheDirectory, "recorte");

    /// <inheritdoc />
    public Task<string> PrepareAsync(string path) => Task.Run(() =>
    {
        using var upright = DecodeUpright(path, PreparedLongSide)
            ?? throw new IOException("La imagen no se puede leer.");
        return Save(upright, Bitmap.CompressFormat.Jpeg!, 92, "derecha.jpg");
    });

    /// <inheritdoc />
    public Task<string> CropAsync(string path, CropArea area) => Task.Run(() =>
    {
        using var source = BitmapFactory.DecodeFile(path) ?? throw new IOException("La imagen no se puede leer.");
        var (x, y, width, height) = area.ToPixels(source.Width, source.Height);
        using var cropped = Bitmap.CreateBitmap(source, x, y, width, height)!;
        using var scaled = Scale(cropped, CroppedLongSide);
        return Save(scaled ?? cropped, Bitmap.CompressFormat.Png!, 100, "recorte.png");
    });

    private static Bitmap? DecodeUpright(string path, int longSide)
    {
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(path, bounds);
        if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0)
        {
            return null;
        }

        var sample = 1;
        while (Math.Max(bounds.OutWidth, bounds.OutHeight) / (sample * 2) >= longSide)
        {
            sample *= 2;
        }

        var bitmap = BitmapFactory.DecodeFile(path, new BitmapFactory.Options { InSampleSize = sample });
        if (bitmap is null)
        {
            return null;
        }

        var rotation = Rotation(path);
        var scaled = Scale(bitmap, longSide);
        if (scaled is not null)
        {
            bitmap.Dispose();
            bitmap = scaled;
        }

        if (rotation == 0)
        {
            return bitmap;
        }

        using var matrix = new Matrix();
        matrix.PostRotate(rotation);
        var rotated = Bitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true);
        bitmap.Dispose();
        return rotated;
    }

    private static int Rotation(string path)
    {
        try
        {
            using var exif = new ExifInterface(path);
            // Valores EXIF de la orientación: 6 = 90°, 3 = 180°, 8 = 270°.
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

    // Una copia reducida si el lado mayor pasa del límite; null si ya cabe.
    private static Bitmap? Scale(Bitmap bitmap, int longSide)
    {
        var current = Math.Max(bitmap.Width, bitmap.Height);
        if (current <= longSide)
        {
            return null;
        }

        var factor = (double)longSide / current;
        return Bitmap.CreateScaledBitmap(
            bitmap, Math.Max(1, (int)(bitmap.Width * factor)), Math.Max(1, (int)(bitmap.Height * factor)), true);
    }

    private static string Save(Bitmap bitmap, Bitmap.CompressFormat format, int quality, string suffix)
    {
        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, $"{Guid.NewGuid():N}_{suffix}");
        using var output = File.Create(target);
        bitmap.Compress(format, quality, output);
        return target;
    }
}
