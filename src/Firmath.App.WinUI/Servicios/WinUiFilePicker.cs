// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

using Microsoft.Windows.Storage.Pickers;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// Selectores de archivos de Windows App SDK (Microsoft.Windows.Storage.Pickers): no necesitan
/// inicializarse con el HWND y devuelven rutas.
/// </summary>
public sealed class WinUiFilePicker(MainWindow ventana) : IFilePicker
{
    /// <inheritdoc />
    public async Task<string?> ElegirPdfAsync()
    {
        var selector = new FileOpenPicker(ventana.AppWindow.Id) { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        selector.FileTypeFilter.Add(".pdf");
        return (await selector.PickSingleFileAsync())?.Path;
    }

    /// <inheritdoc />
    public async Task<string?> ElegirCertificadoAsync()
    {
        var selector = new FileOpenPicker(ventana.AppWindow.Id) { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        selector.FileTypeFilter.Add(".p12");
        selector.FileTypeFilter.Add(".pfx");
        return (await selector.PickSingleFileAsync())?.Path;
    }

    /// <inheritdoc />
    public async Task<string?> ElegirCarpetaAsync()
    {
        var selector = new FolderPicker(ventana.AppWindow.Id) { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        return (await selector.PickSingleFolderAsync())?.Path;
    }
}
