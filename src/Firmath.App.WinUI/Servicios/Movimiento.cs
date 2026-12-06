// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Xaml.Media.Animation;

using Windows.UI.ViewManagement;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// La preferencia de Windows de reducir animaciones ("Efectos de animación" desactivado). Con ella
/// activa, nada se mueve: se navega sin transición y las animaciones van directas al estado final.
/// Los controles de WinUI ya la respetan por su cuenta.
/// </summary>
public sealed class Movimiento
{
    // Se consulta cada vez: el usuario puede cambiarla con la app abierta.
    private readonly UISettings _ajustes = new();

    /// <summary>Si Windows pide no animar.</summary>
    public bool Reducido => !_ajustes.AnimationsEnabled;

    /// <summary>La transición de un paso a otro (dur-paso), o ninguna con movimiento reducido.</summary>
    public NavigationTransitionInfo TransicionDePaso() => Reducido
        ? new SuppressNavigationTransitionInfo()
        : new DrillInNavigationTransitionInfo();

    /// <summary>
    /// La transición entre pasos del flujo de firma, bajo la franja de pasos que no se mueve: el contenido se desliza
    /// desde la derecha al avanzar y desde la izquierda al volver; ninguna con movimiento reducido.
    /// </summary>
    public NavigationTransitionInfo TransicionDentroDelFlujo(bool adelante) => Reducido
        ? new SuppressNavigationTransitionInfo()
        : new SlideNavigationTransitionInfo
        {
            Effect = adelante ? SlideNavigationTransitionEffect.FromRight : SlideNavigationTransitionEffect.FromLeft,
        };
}
