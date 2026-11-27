// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Mis certificados. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class CertificadosPage : Page
{
    public CertificadosPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public CertificadosViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (CertificadosViewModel)e.Parameter;

        // Con la barra lateral a la vista, ella es la salida; sin ella (abierta de paso desde el flujo de firma), este enlace.
        Volver.Visibility = Vista.Oculto(App.Services.GetRequiredService<INavigationService>().NavegacionPrincipalVisible);

        // Al volver de Importar hay certificados nuevos.
        ViewModel.Actualizar();
        base.OnNavigatedTo(e);
    }
}
