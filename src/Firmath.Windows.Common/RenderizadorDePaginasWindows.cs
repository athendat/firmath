// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Runtime.InteropServices;

using Firmath.Core.Pdf;
using Firmath.Presentation.Servicios;

using global::Windows.Data.Pdf;
using global::Windows.Graphics.Imaging;
using global::Windows.Storage.Streams;

namespace Firmath.Windows.Common;

/// <summary>
/// <see cref="IPdfPageRenderer"/> con Windows.Data.Pdf: la página tal como se ve (con su CropBox y su rotación), sobre
/// papel blanco y sin recolorear con el contraste alto, porque el PDF siempre se ve con su color real. Guarda abierto el
/// último documento (Colocar pide la página y luego sus miniaturas) y dibuja de una en una, porque una página de
/// Windows.Data.Pdf no admite dos dibujos a la vez. Algunos cifrados de otras herramientas (AES-256 de MuPDF, por
/// ejemplo) no los abre Windows.Data.Pdf aunque se dé la contraseña: entonces se dibuja una copia sin cifrar que
/// saca el motor PDF en memoria (<see cref="IPdfEngine.DecryptToMemory"/>), sin escribirla en disco.
/// </summary>
public sealed class RenderizadorDePaginasWindows : IPdfPageRenderer, IDisposable
{
    private readonly SemaphoreSlim _turno = new(1, 1);
    private readonly IPdfEngine _motor;
    private DocumentoAbierto? _abierto;

    /// <param name="motor">El motor PDF de la app, que descifra en memoria los PDF que Windows.Data.Pdf no abre.</param>
    public RenderizadorDePaginasWindows(IPdfEngine motor)
    {
        ArgumentNullException.ThrowIfNull(motor);
        _motor = motor;
    }

    /// <inheritdoc />
    public async Task<byte[]> RenderizarPngAsync(string ruta, string? contrasenaPdf, int pagina, int anchoEnPixeles)
    {
        ArgumentException.ThrowIfNullOrEmpty(ruta);
        ArgumentOutOfRangeException.ThrowIfLessThan(anchoEnPixeles, 1);
        await _turno.WaitAsync().ConfigureAwait(false);
        try
        {
            var documento = await AbrirAsync(ruta, contrasenaPdf).ConfigureAwait(false);
            if (pagina < 1 || pagina > documento.PageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(pagina), pagina, "El PDF no tiene esa página.");
            }

            using var pdfPage = documento.GetPage((uint)(pagina - 1));
            var ancho = (uint)anchoEnPixeles;
            var alto = (uint)Math.Max(1, Math.Round(anchoEnPixeles * pdfPage.Size.Height / pdfPage.Size.Width));
            // Papel real: el blanco de la página del PDF, detrás del render; no cambia con el tema (#55).
            var opciones = new PdfPageRenderOptions
            {
                DestinationWidth = ancho,
                DestinationHeight = alto,
                BackgroundColor = global::Windows.UI.Color.FromArgb(255, 255, 255, 255),
                IsIgnoringHighContrast = true,
                BitmapEncoderId = BitmapEncoder.PngEncoderId,
            };
            using var dibujo = new InMemoryRandomAccessStream();
            await pdfPage.RenderToStreamAsync(dibujo, opciones).AsTask().ConfigureAwait(false);
            return await AjustarAsync(dibujo, ancho, alto).ConfigureAwait(false);
        }
        finally
        {
            _turno.Release();
        }
    }

    /// <summary>
    /// Windows.Data.Pdf toma el tamaño de destino en píxeles lógicos y lo multiplica por la escala de la pantalla
    /// del proceso: si el PNG no salió con el tamaño pedido, se reescala a ese tamaño exacto.
    /// </summary>
    private static async Task<byte[]> AjustarAsync(InMemoryRandomAccessStream dibujo, uint ancho, uint alto)
    {
        dibujo.Seek(0);
        var decodificador = await BitmapDecoder.CreateAsync(dibujo).AsTask().ConfigureAwait(false);
        if (decodificador.PixelWidth != ancho || decodificador.PixelHeight != alto)
        {
            var pixeles = await decodificador.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied,
                new BitmapTransform { ScaledWidth = ancho, ScaledHeight = alto, InterpolationMode = BitmapInterpolationMode.Fant },
                ExifOrientationMode.IgnoreExifOrientation,
                ColorManagementMode.DoNotColorManage).AsTask().ConfigureAwait(false);
            using var reescalado = new InMemoryRandomAccessStream();
            var codificador = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, reescalado).AsTask().ConfigureAwait(false);
            codificador.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, ancho, alto, 96, 96, pixeles.DetachPixelData());
            await codificador.FlushAsync().AsTask().ConfigureAwait(false);
            return await LeerAsync(reescalado).ConfigureAwait(false);
        }

        return await LeerAsync(dibujo).ConfigureAwait(false);
    }

    private static async Task<byte[]> LeerAsync(InMemoryRandomAccessStream flujo)
    {
        var bytes = new byte[flujo.Size];
        flujo.Seek(0);
        using var lector = flujo.AsStreamForRead();
        await lector.ReadExactlyAsync(bytes).ConfigureAwait(false);
        return bytes;
    }

    public void Dispose()
    {
        _abierto?.Dispose();
        _abierto = null;
        _turno.Dispose();
    }

    private async Task<PdfDocument> AbrirAsync(string ruta, string? contrasena)
    {
        if (_abierto is { } a && a.Es(ruta, contrasena))
        {
            return a.Documento;
        }

        _abierto?.Dispose();
        _abierto = null;

        // Sin StorageFile: vale con y sin identidad de paquete. El flujo sigue abierto mientras se use el documento.
        var archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        IRandomAccessStream? flujo = null;
        try
        {
            flujo = archivo.AsRandomAccessStream();
            var documento = string.IsNullOrEmpty(contrasena)
                ? await PdfDocument.LoadFromStreamAsync(flujo).AsTask().ConfigureAwait(false)
                : await PdfDocument.LoadFromStreamAsync(flujo, contrasena).AsTask().ConfigureAwait(false);
            _abierto = new DocumentoAbierto(ruta, contrasena, documento, flujo, archivo);
            return documento;
        }
        catch (COMException) when (!string.IsNullOrEmpty(contrasena))
        {
            // Windows.Data.Pdf no abre este cifrado: se dibuja la copia sin cifrar que deja el motor, solo en memoria.
            // Se captura cualquier COMException y no solo 0x80048040: otros cifrados de terceros pueden fallar con otro
            // código, y el único coste de reintentar es un descifrado de más.
            flujo?.Dispose();
            await archivo.DisposeAsync().ConfigureAwait(false);
            return await OpenDecryptedInMemoryAsync(ruta, contrasena).ConfigureAwait(false);
        }
        catch
        {
            flujo?.Dispose();
            await archivo.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task<PdfDocument> OpenDecryptedInMemoryAsync(string path, string password)
    {
        var copy = new MemoryStream(_motor.DecryptToMemory(path, password));
        var stream = copy.AsRandomAccessStream();
        try
        {
            var document = await PdfDocument.LoadFromStreamAsync(stream).AsTask().ConfigureAwait(false);
            _abierto = new DocumentoAbierto(path, password, document, stream, copy);
            return document;
        }
        catch
        {
            stream.Dispose();
            await copy.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private sealed class DocumentoAbierto(string ruta, string? contrasena, PdfDocument documento, params IDisposable[] resources) : IDisposable
    {
        private readonly DateTime _modificado = File.GetLastWriteTimeUtc(ruta);

        public PdfDocument Documento { get; } = documento;

        /// <summary>El mismo archivo, con la misma contraseña y sin cambios desde que se abrió.</summary>
        public bool Es(string otraRuta, string? otraContrasena) =>
            string.Equals(ruta, otraRuta, StringComparison.OrdinalIgnoreCase)
            && string.Equals(contrasena ?? string.Empty, otraContrasena ?? string.Empty, StringComparison.Ordinal)
            && File.GetLastWriteTimeUtc(ruta) == _modificado;

        public void Dispose()
        {
            foreach (var resource in resources) resource.Dispose();
        }
    }
}
