// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// La preferencia de Android de quitar animaciones (escala de animación a 0 en Accesibilidad u
/// Opciones de desarrollador). Con ella activa, nada se mueve: se navega sin animación y las
/// animaciones van directas al estado final.
/// </summary>
public sealed class Movimiento
{
    /// <summary>Si el sistema pide no animar. Se consulta cada vez: puede cambiar con la app abierta.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Servicio inyectable: las vistas lo reciben por DI.")]
    public bool Reducido
    {
        get
        {
#if ANDROID
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                return !Android.Animation.ValueAnimator.AreAnimatorsEnabled();
            }

            var resolver = Android.App.Application.Context.ContentResolver;
            return Android.Provider.Settings.Global.GetFloat(resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;
#else
            return false;
#endif
        }
    }
}
