// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

using Bitmap = Android.Graphics.Bitmap;
using BitmapFactory = Android.Graphics.BitmapFactory;
using Path = System.IO.Path;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="ISelectorDeImagenes"/> con el selector de fotos de MAUI (la galería). La imagen elegida o fotografiada se
/// copia a la caché (<see cref="ArchivosRecibidos.LimpiarCopias"/> la borra al arrancar) y, si no es PNG ni JPG (WebP,
/// HEIC...), se convierte a PNG: es lo único que acepta Crear mi firma.
/// </summary>
public sealed class SelectorDeImagenesEnAndroid : ISelectorDeImagenes
{
    // Misma carpeta que las demás copias elegidas por el usuario: se borra al arrancar.
    private const string CopiasDelSelector = "2203693cc04e0be7f4f024d5f9499e13";

    /// <inheritdoc />
    public async Task<string?> ElegirImagenAsync()
    {
        #pragma warning disable CS0618 // PickPhotosAsync admite varias fotos; aquí solo se necesita una.
        var foto = await MediaPicker.Default.PickPhotoAsync().ConfigureAwait(true);
#pragma warning restore CS0618
        return await CopiarAsync(foto).ConfigureAwait(true);
    }

    /// <summary>Abre la cámara y devuelve la foto, o <see langword="null"/> si el usuario cancela o no hay cámara.</summary>
    public static async Task<string?> FotografiarAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            return null;
        }

        var foto = await MediaPicker.Default.CapturePhotoAsync().ConfigureAwait(true);
        return await CopiarAsync(foto).ConfigureAwait(true);
    }

    private static async Task<string?> CopiarAsync(FileResult? foto)
    {
        if (foto is null)
        {
            return null;
        }

        var carpeta = Path.Combine(FileSystem.CacheDirectory, CopiasDelSelector);
        Directory.CreateDirectory(carpeta);
        var bytes = await LeerAsync(foto).ConfigureAwait(false);
        var esPng = bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]);
        var esJpg = bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]);
        var nombre = Path.GetFileName(foto.FileName);
        if (!esPng && !esJpg)
        {
            bytes = await Task.Run(() => APng(bytes)).ConfigureAwait(false) ?? bytes;
            nombre = Path.ChangeExtension(nombre, ".png");
        }

        var ruta = Path.Combine(carpeta, $"{Guid.NewGuid():N}_{nombre}");
        await File.WriteAllBytesAsync(ruta, bytes).ConfigureAwait(false);
        return ruta;
    }

    private static async Task<byte[]> LeerAsync(FileResult foto)
    {
        await using var origen = await foto.OpenReadAsync().ConfigureAwait(false);
        using var memoria = new MemoryStream();
        await origen.CopyToAsync(memoria).ConfigureAwait(false);
        return memoria.ToArray();
    }

    private static byte[]? APng(byte[] bytes)
    {
        using var mapa = BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length);
        if (mapa is null)
        {
            return null;
        }

        using var salida = new MemoryStream();
        mapa.Compress(Bitmap.CompressFormat.Png!, 100, salida);
        return salida.ToArray();
    }
}
