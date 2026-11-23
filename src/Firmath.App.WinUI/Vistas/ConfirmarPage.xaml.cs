// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Confirmar;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Confirmar. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class ConfirmarPage : Page
{
    public ConfirmarPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public ConfirmarViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (ConfirmarViewModel)e.Parameter;
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        base.OnNavigatedTo(e);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        base.OnNavigatedFrom(e);
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmarViewModel.EnfocarContrasena) && ViewModel.EnfocarContrasena)
        {
            CampoContrasena.Focus(FocusState.Programmatic);
            ViewModel.EnfocarContrasena = false;
        }
    }
}
