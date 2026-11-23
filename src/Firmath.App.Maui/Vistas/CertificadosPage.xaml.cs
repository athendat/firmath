// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;

namespace Firmath.App.Maui.Vistas;

/// <summary>Mis certificados. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class CertificadosPage : ContentPage
{
    public CertificadosPage()
    {
        InitializeComponent();
    }

    // Al volver de Importar hay certificados nuevos.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        (BindingContext as CertificadosViewModel)?.Actualizar();
    }
}
