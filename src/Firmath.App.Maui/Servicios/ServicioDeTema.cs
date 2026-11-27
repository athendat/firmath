// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Temas;
using Firmath.Presentation.Temas;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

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
    public Tema Actual { get; private set; } = Tema.DelSistema;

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
        if (Actual == Tema.DelSistema && Application.Current is { } app)
        {
            PonerTokens(app, app.RequestedTheme);
        }
    }

    /// <summary>
    /// Pinta las barras del sistema con el tema efectivo. MauiProgram lo llama cuando la actividad vuelve al frente,
    /// porque el tema se aplica antes de que exista la ventana de Android.
    /// </summary>
    public static void PintarBarrasDelSistema()
    {
        if (Application.Current is { } app)
        {
            PintarBarras(TokensActuales(app.Resources.MergedDictionaries));
        }
    }

    // El diccionario de tokens del tema que está puesto (Papel o Papel nocturno), o nulo si aún no hay ninguno.
    private static ResourceDictionary? TokensActuales(ICollection<ResourceDictionary> combinados) =>
        combinados.FirstOrDefault(d => d is Papel or PapelNocturno);

    private static void PonerTokens(Application app, AppTheme efectivo)
    {
        var combinados = app.Resources.MergedDictionaries;
        var oscuro = efectivo == AppTheme.Dark;
        var actual = TokensActuales(combinados);
        if (actual is null || (actual is PapelNocturno) != oscuro)
        {
            if (actual is not null)
            {
                combinados.Remove(actual);
            }

            actual = oscuro ? new PapelNocturno() : new Papel();
            combinados.Add(actual);
        }

        PintarBarras(actual);
    }

    // Barra de estado (y de navegación, si la hay) del color papel del tema, con iconos oscuros en Papel y claros en
    // Papel nocturno. Sin esto Android usa colorPrimaryDark, que no cambia con el tema de FIRMATH.
    // El fondo de la ventana, también papel: Shell cambia de página con un fundido cruzado y, a mitad, asoma el fondo de
    // la ventana. El de Maui.MainTheme sigue el modo noche del teléfono, no el tema de FIRMATH, así que en Papel con el
    // teléfono en modo noche toda la pantalla, barra inferior incluida, se oscurecía un instante (y en Papel nocturno
    // con el teléfono en modo claro, se aclaraba).
    private static void PintarBarras(ResourceDictionary? tokens)
    {
#if ANDROID
        var ventana = Platform.CurrentActivity?.Window;
        if (ventana is null || tokens is null || !tokens.TryGetValue("papel", out var valor) || valor is not Color papel)
        {
            return;
        }

        var claro = tokens is Papel;
        var color = papel.ToPlatform();
        var iconos = AndroidX.Core.View.WindowCompat.GetInsetsController(ventana, ventana.DecorView);
        ventana.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(color));

        // Obsoletos desde Android 15 (de borde a borde), pero la app se excluye de él (maui_edgetoedge_optout) y
        // ahí siguen pintando la barra.
#pragma warning disable CA1422
        ventana.SetStatusBarColor(color);
        iconos!.AppearanceLightStatusBars = claro;

        // Los iconos oscuros de la barra de navegación llegan en Android 8.1; antes se deja la del sistema.
        if (OperatingSystem.IsAndroidVersionAtLeast(27))
        {
            ventana.SetNavigationBarColor(color);
            iconos.AppearanceLightNavigationBars = claro;
        }
#pragma warning restore CA1422
#endif
    }
}
