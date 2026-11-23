// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="Firmath.Presentation.Servicios.IFilePicker"/> con el selector de Archivos de MAUI. En API 29+ MAUI copia el archivo elegido a la
/// caché y devuelve esa ruta (no la URI), que basta porque solo se leen sus bytes. Las copias se borran al
/// arrancar (<see cref="ArchivosRecibidos.LimpiarCopias"/>), porque pueden contener el .p12.
/// </summary>
public sealed class MauiFilePicker : Firmath.Presentation.Servicios.IFilePicker
{
    // Muchos proveedores informan de .p12/.pfx como octet-stream: sin él, el filtro los oculta. El contenido se
    // comprueba después al abrirlo con la contraseña.
    private static readonly FilePickerFileType TiposDeCertificado = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.Android] = ["application/x-pkcs12", "application/pkcs12", "application/x-pkcs12-certificate", "application/octet-stream"],
    });

    /// <inheritdoc />
    public Task<string?> ElegirPdfAsync() => ElegirAsync(FilePickerFileType.Pdf);

    /// <inheritdoc />
    public Task<string?> ElegirCertificadoAsync() => ElegirAsync(TiposDeCertificado);

    /// <inheritdoc />
    /// <remarks>En Android los firmados van siempre a Archivos › FIRMATH › Firmados: no se elige carpeta.</remarks>
    public Task<string?> ElegirCarpetaAsync() => Task.FromResult<string?>(null);

    private static async Task<string?> ElegirAsync(FilePickerFileType tipos)
    {
        var elegido = await FilePicker.Default.PickAsync(new PickOptions { FileTypes = tipos }).ConfigureAwait(true);
        return elegido?.FullPath;
    }
}
