// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Diagnostics;

using Firmath.Presentation.Servicios;

namespace Firmath.App.WinUI.Servicios;

/// <summary>Abre una dirección web en el navegador predeterminado de Windows.</summary>
public sealed class AbridorDeEnlaces : IAbridorDeEnlaces
{
    /// <inheritdoc />
    public Task AbrirAsync(Uri direccion)
    {
        ArgumentNullException.ThrowIfNull(direccion);
        using var proceso = Process.Start(new ProcessStartInfo(direccion.AbsoluteUri) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}
