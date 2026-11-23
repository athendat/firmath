// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

using Microsoft.UI.Dispatching;

namespace Firmath.App.WinUI.Servicios;

/// <summary><see cref="IDispatcher"/> sobre la <see cref="DispatcherQueue"/> del hilo de interfaz.</summary>
public sealed class WinUiDispatcher(DispatcherQueue cola) : IDispatcher
{
    /// <inheritdoc />
    public bool EnHiloUi => cola.HasThreadAccess;

    /// <inheritdoc />
    public Task InvokeAsync(Action accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        if (cola.HasThreadAccess)
        {
            accion();
            return Task.CompletedTask;
        }

        var terminado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var encolado = cola.TryEnqueue(() =>
        {
            try
            {
                accion();
                terminado.SetResult();
            }
            catch (Exception ex)
            {
                terminado.SetException(ex);
            }
        });
        if (!encolado)
        {
            terminado.SetException(new InvalidOperationException("La ventana ya se cerró."));
        }

        return terminado.Task;
    }
}
