// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Servicios;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// El tema de Windows: asigna el interruptor de la ventana principal (<see cref="MainWindow.AplicarTema"/>). No guarda
/// estado ni conoce colores; la ventana se obtiene al aplicar, porque aún no existe cuando se registra el servicio.
/// </summary>
internal sealed class ServicioDeTemaEnLaVentana(Func<MainWindow> ventana) : IServicioDeTema
{
    /// <inheritdoc />
    public void Aplicar(Tema tema) => ventana().AplicarTema(tema);
}
