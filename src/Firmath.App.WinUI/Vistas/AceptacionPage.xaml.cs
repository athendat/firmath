// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Legal;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>«Antes de empezar»: la aceptación de los textos legales. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class AceptacionPage : Page
{
    public AceptacionPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public AceptacionViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (AceptacionViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
