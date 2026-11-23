// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Tests.Dobles;

// ViewModels que hacen de pantallas del flujo hasta que existan las de verdad.

internal sealed class ColocarDePrueba : INavegable
{
    public object? Parametro { get; private set; }

    public Task AlLlegarAsync(object? parametro)
    {
        Parametro = parametro;
        return Task.CompletedTask;
    }
}

internal sealed class ConfirmarDePrueba;

internal sealed class FirmadoDePrueba : IVaciaLaPila;

internal sealed class AjustesDePrueba;
