// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>
/// El menú del Explorador simulado: «Firmar con FIRMATH» sobre un PDF. Lo que llega antes de que la app esté lista
/// se guarda, como hace la activación real con la app cerrada.
/// </summary>
internal sealed class ExploradorSimulado : IShellIntegration
{
    private readonly List<string> _pendientes = [];
    private Func<string, Task>? _abrir;

    public void AlRecibirArchivo(Func<string, Task> abrir)
    {
        _abrir = abrir;
        foreach (var ruta in _pendientes)
        {
            abrir(ruta).GetAwaiter().GetResult();
        }

        _pendientes.Clear();
    }

    /// <summary>El usuario elige «Firmar con FIRMATH» sobre <paramref name="ruta"/>.</summary>
    public Task FirmarConFirmathAsync(string ruta)
    {
        if (_abrir is null)
        {
            _pendientes.Add(ruta);
            return Task.CompletedTask;
        }

        return _abrir(ruta);
    }
}
