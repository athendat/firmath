// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Legal;

namespace Firmath.App.Maui.Vistas;

/// <summary>«Antes de empezar». La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class AceptacionPage : ContentPage
{
    public AceptacionPage()
    {
        InitializeComponent();
    }

    /// <summary>Tocar el texto de la casilla la marca o desmarca, como en Android.</summary>
    private void CasillaTocada(object? sender, TappedEventArgs e)
    {
        if (BindingContext is AceptacionViewModel vm)
        {
            vm.Acepto = !vm.Acepto;
        }
    }
}
