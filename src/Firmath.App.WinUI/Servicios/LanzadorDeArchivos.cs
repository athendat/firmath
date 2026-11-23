// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Diagnostics;

using Firmath.Presentation.Servicios;

namespace Firmath.App.WinUI.Servicios;

/// <summary>Abre archivos con el programa del sistema y los muestra en el Explorador.</summary>
public sealed class LanzadorDeArchivos : ILanzadorDeArchivos
{
    /// <inheritdoc />
    public Task AbrirAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        using var proceso = Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task MostrarEnCarpetaAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        var inicio = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
        inicio.ArgumentList.Add("/select,");
        inicio.ArgumentList.Add(ruta);
        using var proceso = Process.Start(inicio);
        return Task.CompletedTask;
    }
}
