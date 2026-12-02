// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Verificar;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

using Windows.System;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Verificar. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class VerificarPage : Page
{
    public VerificarPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public VerificarViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (VerificarViewModel)e.Parameter;

        // Con la barra lateral a la vista, ella es la salida; sin ella (abierta de paso desde el flujo de firma), este enlace.
        Volver.Visibility = Vista.Oculto(App.Services.GetRequiredService<INavigationService>().NavegacionPrincipalVisible);
        Contenido.Focus(FocusState.Programmatic);
        base.OnNavigatedTo(e);
    }

    /// <summary>Esc o la tecla Atrás: el ViewModel decide si hay adónde volver (solo desde Colocar).</summary>
    private void Contenido_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is (VirtualKey.Escape or VirtualKey.GoBack) && ViewModel is { } vm && vm.AtrasCommand.CanExecute(null))
        {
            vm.AtrasCommand.Execute(null);
            e.Handled = true;
        }
    }
}
