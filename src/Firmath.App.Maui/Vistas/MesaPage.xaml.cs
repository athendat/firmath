// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;

namespace Firmath.App.Maui.Vistas;

/// <summary>La Mesa. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class MesaPage : ContentPage
{
    public MesaPage()
    {
        InitializeComponent();
    }

    // Al volver de Mis certificados o de Importar, la etiqueta y el aviso pueden haber cambiado.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        (BindingContext as MesaViewModel)?.Actualizar();
    }

    // En el arranque en frío la Mesa aparece antes de recibir su ViewModel.
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        (BindingContext as MesaViewModel)?.Actualizar();
    }
}
