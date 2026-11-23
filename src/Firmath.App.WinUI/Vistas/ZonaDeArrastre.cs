// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Lo común de las zonas donde se suelta un archivo desde el Explorador.</summary>
internal static class ZonaDeArrastre
{
    /// <summary>
    /// Acepta cualquier archivo: leer los elementos es asíncrono y DragOver no lo es. Si no es lo que se
    /// esperaba, el caso de uso lo explica en pantalla.
    /// </summary>
    public static bool Aceptar(DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return false;
        }

        e.AcceptedOperation = DataPackageOperation.Copy;
        e.DragUIOverride.IsCaptionVisible = false;
        e.DragUIOverride.IsGlyphVisible = false;
        return true;
    }

    /// <summary>La ruta del primer archivo soltado, o null.</summary>
    public static async Task<string?> RutaSoltadaAsync(DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            return null;
        }

        var aplazo = e.GetDeferral();
        try
        {
            var elementos = await e.DataView.GetStorageItemsAsync();
            return elementos.OfType<StorageFile>().FirstOrDefault()?.Path;
        }
        finally
        {
            aplazo.Complete();
        }
    }
}
