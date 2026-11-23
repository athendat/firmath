// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

using Microsoft.Windows.Storage.Pickers;

namespace Firmath.App.WinUI.Servicios;

/// <summary>Elige la foto de la firma o el logo con el selector de archivos de Windows App SDK.</summary>
public sealed class WinUiSelectorDeImagenes(MainWindow ventana) : ISelectorDeImagenes
{
    /// <inheritdoc />
    public async Task<string?> ElegirImagenAsync()
    {
        var selector = new FileOpenPicker(ventana.AppWindow.Id) { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
        selector.FileTypeFilter.Add(".png");
        selector.FileTypeFilter.Add(".jpg");
        selector.FileTypeFilter.Add(".jpeg");
        return (await selector.PickSingleFileAsync())?.Path;
    }
}
