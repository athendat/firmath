// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Verificar;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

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

        base.OnNavigatedTo(e);
    }

    /// <summary>
    /// Esc o Alt+Izquierda: el ViewModel decide si hay adónde volver. Si no puede actuar, la tecla sigue su curso.
    /// </summary>
    private void Atras_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (ViewModel is { } vm && vm.AtrasCommand.CanExecute(null))
        {
            vm.AtrasCommand.Execute(null);
            args.Handled = true;
        }
        else
        {
            args.Handled = false;
        }
    }
}
