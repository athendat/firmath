// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Temas;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// Pinta las barras del sistema de Android con Papel. La app es siempre clara (ADR 0007): el modo noche del teléfono no la
/// cambia. Papel está fusionado en App.xaml y las vistas lo usan con DynamicResource.
/// </summary>
public static class BarrasDelSistema
{
    /// <summary>
    /// MauiProgram lo llama cuando la actividad vuelve al frente, porque al crear la ventana todavía no existe la actividad
    /// de Android.
    /// </summary>
    public static void Pintar() => PintarBarras(PapelDeLaApp());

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
