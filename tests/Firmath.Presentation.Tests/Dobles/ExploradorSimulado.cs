// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>
/// El menú del Explorador simulado: «Firmar con FIRMATH» sobre un archivo. Lo que llega antes de que la app esté lista
/// se guarda, como hace la activación real con la app cerrada.
/// </summary>
internal sealed class ExploradorSimulado : IShellIntegration
{
    private readonly List<string> _pendientes = [];
    private Func<string, Task>? _recibir;

    public void AlRecibirArchivo(Func<string, Task> recibir)
    {
        _recibir = recibir;
        foreach (var ruta in _pendientes)
        {
            recibir(ruta).GetAwaiter().GetResult();
        }

        _pendientes.Clear();
    }

    /// <summary>El usuario elige «Firmar con FIRMATH» sobre <paramref name="ruta"/>.</summary>
    public Task FirmarConFirmathAsync(string ruta)
    {
        if (_recibir is null)
        {
            _pendientes.Add(ruta);
            return Task.CompletedTask;
        }

        return _recibir(ruta);
    }
}
