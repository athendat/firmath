// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Temas;
using Firmath.Presentation.Temas;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IThemeService"/> de Android. Fija el tema de la app y cambia en caliente el
/// diccionario de tokens (Papel o Papel nocturno), que las vistas usan con DynamicResource.
/// Con "Del sistema" sigue los cambios de modo noche del teléfono.
/// </summary>
public sealed class ServicioDeTema : IThemeService
{
    private bool _suscrito;

    /// <inheritdoc />
    public Tema Actual { get; private set; } = Tema.ComoWindows;

    /// <inheritdoc />
    public void Aplicar(Tema tema)
    {
        var app = Application.Current ?? throw new InvalidOperationException("La app aún no existe.");
        if (!_suscrito)
        {
            app.RequestedThemeChanged += (_, e) => PonerTokens(app, e.RequestedTheme);
            _suscrito = true;
        }

        Actual = tema;
        app.UserAppTheme = tema switch
        {
            Tema.Claro => AppTheme.Light,
            Tema.Oscuro => AppTheme.Dark,
            _ => AppTheme.Unspecified,
        };

        // RequestedTheme ya tiene en cuenta UserAppTheme.
        PonerTokens(app, app.RequestedTheme);
    }

    /// <summary>
    /// Vuelve a leer el tema del sistema. Android lo llama cuando cambia el modo noche con la app
    /// abierta (MainActivity declara UiMode en ConfigurationChanges y no se recrea).
    /// </summary>
    public void AlCambiarElSistema()
    {
        // Con Claro u Oscuro elegidos, el modo noche del sistema no cambia nada.
        if (Actual == Tema.ComoWindows && Application.Current is { } app)
        {
            PonerTokens(app, app.RequestedTheme);
        }
    }

    private static void PonerTokens(Application app, AppTheme efectivo)
    {
        var combinados = app.Resources.MergedDictionaries;
        var oscuro = efectivo == AppTheme.Dark;
        var actual = combinados.FirstOrDefault(d => d is Papel or PapelNocturno);
        if (actual is not null && (actual is PapelNocturno) == oscuro)
        {
            return;
        }

        if (actual is not null)
        {
            combinados.Remove(actual);
        }

        combinados.Add(oscuro ? new PapelNocturno() : new Papel());
    }
}
