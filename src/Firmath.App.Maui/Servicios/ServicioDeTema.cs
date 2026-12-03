// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Temas;
using Firmath.Presentation.Temas;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IThemeService"/> de Android. La app es siempre clara: Claro y Del sistema muestran Papel, también con el
/// teléfono en modo noche (ADR 0007). Papel está fusionado en App.xaml y las vistas lo usan con DynamicResource.
/// </summary>
public sealed class ServicioDeTema : IThemeService
{
    /// <inheritdoc />
    public Tema Actual { get; private set; } = Tema.Claro;

    /// <inheritdoc />
    public void Aplicar(Tema tema)
    {
        var app = Application.Current ?? throw new InvalidOperationException("La app aún no existe.");
        Actual = tema;

        // Fijado en claro: el modo noche del teléfono no cambia FIRMATH.
        app.UserAppTheme = AppTheme.Light;
        PintarBarras(PapelDeLaApp());
    }

    /// <summary>
    /// Pinta las barras del sistema con Papel. MauiProgram lo llama cuando la actividad vuelve al frente,
    /// porque el tema se aplica antes de que exista la ventana de Android.
    /// </summary>
    public static void PintarBarrasDelSistema() => PintarBarras(PapelDeLaApp());

    // El diccionario de Papel fusionado en la app, o nulo si la app aún no existe.
    private static Papel? PapelDeLaApp() =>
        Application.Current?.Resources.MergedDictionaries.OfType<Papel>().FirstOrDefault();

    // Barra de estado (y de navegación, si la hay) del color papel, con iconos oscuros sobre él. Sin esto Android usa
    // colorPrimaryDark, que no cambia con el tema de FIRMATH.
    // El fondo de la ventana, también papel: Shell cambia de página con un fundido cruzado y, a mitad, asoma el fondo de
    // la ventana. El de Maui.MainTheme sigue el modo noche del teléfono, no el tema de FIRMATH, así que con el teléfono en
    // modo noche toda la pantalla, barra inferior incluida, se oscurecía un instante.
    private static void PintarBarras(Papel? papel)
    {
#if ANDROID
        var ventana = Platform.CurrentActivity?.Window;
        if (ventana is null || papel is null || !papel.TryGetValue("papel", out var valor) || valor is not Color color)
        {
            return;
        }

        var nativo = color.ToPlatform();
        var iconos = AndroidX.Core.View.WindowCompat.GetInsetsController(ventana, ventana.DecorView);
        ventana.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(nativo));

        // Obsoletos desde Android 15 (de borde a borde), pero la app se excluye de él (maui_edgetoedge_optout) y
        // ahí siguen pintando la barra.
#pragma warning disable CA1422
        ventana.SetStatusBarColor(nativo);
        iconos!.AppearanceLightStatusBars = true;

        // Los iconos oscuros de la barra de navegación llegan en Android 8.1; antes se deja la del sistema.
        if (OperatingSystem.IsAndroidVersionAtLeast(27))
        {
            ventana.SetNavigationBarColor(nativo);
            iconos.AppearanceLightNavigationBars = true;
        }
#pragma warning restore CA1422
#endif
    }
}
