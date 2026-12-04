// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;

using Firmath.Presentation.Servicios;

using Color = Android.Graphics.Color;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IPdfPageRenderer"/> con <c>android.graphics.pdf.PdfRenderer</c>: dibuja la página tal como se ve (con su
/// CropBox y su rotación), con su color real y sobre papel blanco. PdfRenderer solo deja una página abierta a la vez
/// y no es seguro entre hilos, así que las peticiones se hacen una tras otra. Con contraseña solo funciona desde
/// Android 15 (API 35); antes, PdfRenderer no abre un PDF protegido y el visor falla (Colocar muestra la hoja en blanco).
/// </summary>
public sealed class RenderizadorDePaginasEnAndroid : IPdfPageRenderer, IDisposable
{
    private readonly SemaphoreSlim _turno = new(1, 1);

    /// <inheritdoc />
    public async Task<byte[]> RenderizarPngAsync(string ruta, string? contrasenaPdf, int pagina, int anchoEnPixeles)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        await _turno.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(() => Renderizar(ruta, contrasenaPdf, pagina, anchoEnPixeles)).ConfigureAwait(false);
        }
        finally
        {
            _turno.Release();
        }
    }

    public void Dispose() => _turno.Dispose();

    private static byte[] Renderizar(string ruta, string? contrasena, int pagina, int ancho)
    {
        using var descriptor = ParcelFileDescriptor.Open(new Java.IO.File(ruta), ParcelFileMode.ReadOnly)
            ?? throw new IOException("No se pudo abrir el PDF.");
        using var visor = Abrir(descriptor, contrasena);
        using var hoja = visor.OpenPage(pagina - 1) ?? throw new IOException("No se pudo abrir la página.");

        var alto = Math.Max(1, (int)Math.Round((double)ancho * hoja.Height / hoja.Width));
        using var mapa = Bitmap.CreateBitmap(ancho, alto, Bitmap.Config.Argb8888!)!;
        // Papel real: blanco, porque PdfRenderer deja transparente lo que la página no pinta.
        mapa.EraseColor(Color.White);
        hoja.Render(mapa, null, null, PdfRenderMode.ForDisplay);

        using var flujo = new MemoryStream();
        mapa.Compress(Bitmap.CompressFormat.Png!, 100, flujo);
        return flujo.ToArray();
    }

    private static PdfRenderer Abrir(ParcelFileDescriptor descriptor, string? contrasena)
    {
        if (!string.IsNullOrEmpty(contrasena) && OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            using var parametros = new Android.Graphics.Pdf.LoadParams.Builder().SetPassword(contrasena)!.Build()!;
            return new PdfRenderer(descriptor, parametros);
        }

        return new PdfRenderer(descriptor);
    }
}
