// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// <see cref="IDispatcher"/> del hilo de la ventana para lo que se crea antes que la ventana (la activación se lee en
/// <c>Main</c>). Solo se usa con la app ya lista: hasta entonces, la integración con el Explorador guarda los PDF.
/// </summary>
internal sealed class DespachadorDeLaVentana : IDispatcher
{
    private static WinUiDispatcher Actual => new(App.DispatcherQueue);

    /// <inheritdoc />
    public bool EnHiloUi => App.DispatcherQueue is { HasThreadAccess: true };

    /// <inheritdoc />
    public Task InvokeAsync(Action accion) => Actual.InvokeAsync(accion);
}
