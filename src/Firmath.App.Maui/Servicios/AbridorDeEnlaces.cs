// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="Firmath.Presentation.Servicios.IAbridorDeEnlaces"/> con el navegador del teléfono. Android 11+ necesita
/// la consulta de navegadores declarada en el manifiesto (<c>queries</c>).
/// </summary>
public sealed class AbridorDeEnlaces : Firmath.Presentation.Servicios.IAbridorDeEnlaces
{
    /// <inheritdoc />
    public Task AbrirAsync(Uri direccion)
    {
        ArgumentNullException.ThrowIfNull(direccion);
        return Browser.Default.OpenAsync(direccion, BrowserLaunchMode.SystemPreferred);
    }
}
