// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;


namespace Firmath.App.WinUI.Vistas;

/// <summary>Ajustes. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class AjustesPage : Page
{
    public AjustesPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public AjustesViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (AjustesViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
