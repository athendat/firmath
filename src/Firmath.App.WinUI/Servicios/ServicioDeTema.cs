// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Temas;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// <see cref="IThemeService"/> de Windows. El tema se aplica a la ventana (Application.RequestedTheme
/// solo se puede fijar al arrancar): sus colores, su material y su modo, en el elemento raíz.
/// </summary>
public sealed class ServicioDeTema(MainWindow ventana) : IThemeService
{
    /// <inheritdoc />
    public Tema Actual { get; private set; } = Tema.Claro;

    /// <inheritdoc />
    public void Aplicar(Tema tema)
    {
        Actual = tema;
        ventana.AplicarTema(tema);
    }
}
