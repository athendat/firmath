// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Servicios;

/// <summary><see cref="Firmath.Presentation.Servicios.IDispatcher"/> sobre el hilo principal de MAUI.</summary>
public sealed class MauiDispatcher : Firmath.Presentation.Servicios.IDispatcher
{
    /// <inheritdoc />
    public bool EnHiloUi => MainThread.IsMainThread;

    /// <inheritdoc />
    public Task InvokeAsync(Action accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        if (MainThread.IsMainThread)
        {
            accion();
            return Task.CompletedTask;
        }

        return MainThread.InvokeOnMainThreadAsync(accion);
    }
}
