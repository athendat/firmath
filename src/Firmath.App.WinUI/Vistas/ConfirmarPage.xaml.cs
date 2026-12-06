// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Confirmar;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Confirmar, el paso 3 dentro de <see cref="FlujoDeFirmaPage"/>. Recibe su ViewModel como parámetro de navegación.
/// Escucha al ViewModel mientras está cargada y no entre navegaciones: el Frame interior no avisa a su página cuando
/// el Frame de la ventana lleva a otra pantalla.
/// </summary>
public sealed partial class ConfirmarPage : Page
{
    public ConfirmarPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            AtenderFoco();
        };
        Unloaded += (_, _) => ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public ConfirmarViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (ConfirmarViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConfirmarViewModel.EnfocarContrasena))
        {
            AtenderFoco();
        }
    }

    // Una petición de foco que llegó antes de cargar la página se atiende al cargarla.
    private void AtenderFoco()
    {
        if (ViewModel.EnfocarContrasena)
        {
            CampoContrasena.Focus(FocusState.Programmatic);
            ViewModel.EnfocarContrasena = false;
        }
    }
}
