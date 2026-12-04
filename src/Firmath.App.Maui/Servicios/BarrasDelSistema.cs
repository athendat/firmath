// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Temas;
#if ANDROID
using Microsoft.Maui.Platform;
#endif

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// Pinta las barras del sistema de Android con el esquema que se ve ahora (Papel o Papel nocturno, según
/// <see cref="Application.RequestedTheme"/>) y con los iconos claros u oscuros que le corresponden. Es la única pieza que
/// reacciona por código al cambio de tema: el resto de la app cambia con los tokens.
/// </summary>
public static class BarrasDelSistema
{
    /// <summary>
    /// Se suscribe a <see cref="Application.RequestedThemeChanged"/>: cada vez que cambia el tema (Ajustes o el modo del
    /// teléfono con Sistema), repinta las barras. Lo llama App al crearse.
    /// </summary>
    public static void SeguirElTema(Application aplicacion) =>
        aplicacion.RequestedThemeChanged += (_, _) => Pintar();

    /// <summary>
    /// MauiProgram lo llama cuando la actividad vuelve al frente, porque al crear la ventana todavía no existe la actividad
    /// de Android; y <see cref="SeguirElTema"/>, cada vez que cambia el tema.
    /// </summary>
    public static void Pintar()
    {
        // Barra de estado (y de navegación, si la hay) del color papel del esquema actual, con iconos oscuros sobre el papel
        // claro y claros sobre el nocturno. Sin esto Android usa colorPrimaryDark, que no cambia con el tema de FIRMATH.
        // El fondo de la ventana, también papel: Shell cambia de página con un fundido cruzado y, a mitad, asoma el fondo de
        // la ventana. El de Maui.MainTheme sigue el modo noche del teléfono, no el tema de FIRMATH.
#if ANDROID
        var ventana = Platform.CurrentActivity?.Window;
        if (ventana is null)
        {
            return;
        }

        var oscuro = Application.Current?.RequestedTheme == AppTheme.Dark;
        var (claro, nocturno) = Tokens.ValoresDe("papel");
        var nativo = ((Color)(oscuro ? nocturno : claro)).ToPlatform();
        var iconos = AndroidX.Core.View.WindowCompat.GetInsetsController(ventana, ventana.DecorView);
        ventana.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(nativo));

        // Obsoletos desde Android 15 (de borde a borde), pero la app se excluye de él (maui_edgetoedge_optout) y
        // ahí siguen pintando la barra.
#pragma warning disable CA1422
        ventana.SetStatusBarColor(nativo);
        iconos!.AppearanceLightStatusBars = !oscuro;

        // Los iconos oscuros de la barra de navegación llegan en Android 8.1; antes se deja la del sistema.
        if (OperatingSystem.IsAndroidVersionAtLeast(27))
        {
            ventana.SetNavigationBarColor(nativo);
            iconos.AppearanceLightNavigationBars = !oscuro;
        }
#pragma warning restore CA1422
#endif
    }
}
