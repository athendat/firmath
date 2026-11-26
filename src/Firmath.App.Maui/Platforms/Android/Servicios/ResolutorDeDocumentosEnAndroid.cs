// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Content;

using Firmath.Presentation.Servicios;

using AndroidUri = Android.Net.Uri;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IResolutorDeDocumentos"/> de Android. Un reciente guarda la URI <c>content://</c> de MediaStore del firmado
/// (API 29+) o su ruta (API 24–28). La URI se copia a la caché con el nombre del archivo; si MediaStore ya no la conoce
/// (el archivo se borró, o la app se reinstaló y perdió la propiedad), devuelve null y el reciente se quita.
/// </summary>
public sealed class ResolutorDeDocumentosEnAndroid : IResolutorDeDocumentos
{
    /// <inheritdoc />
    public Task<string?> ObtenerRutaLocalAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        return Task.Run<string?>(() =>
        {
            if (!ruta.StartsWith("content://", StringComparison.Ordinal))
            {
                return File.Exists(ruta) ? ruta : null;
            }

            try
            {
                return ArchivosRecibidos.CopiarALaCache(Android.App.Application.Context.ContentResolver!, AndroidUri.Parse(ruta)!);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Java.Lang.Exception)
            {
                // FileNotFound, SecurityException o IllegalArgumentException: ya no se puede leer.
                return null;
            }
        });
    }
}
