// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.App.Maui.Temas;
using Firmath.Presentation.Confirmar;

namespace Firmath.App.Maui.Vistas;

/// <summary>Confirmar. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class ConfirmarPage : ContentPage
{
    private ConfirmarViewModel? _vm;

    public ConfirmarPage()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null)
        {
            _vm.PropertyChanged -= AlCambiar;
        }

        _vm = BindingContext as ConfirmarViewModel;
        if (_vm is not null)
        {
            _vm.PropertyChanged += AlCambiar;
        }
    }

    private void AlCambiar(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ConfirmarViewModel.EnfocarContrasena) when _vm!.EnfocarContrasena:
                CampoContrasena.Focus();
                _vm.EnfocarContrasena = false;
                break;
            case nameof(ConfirmarViewModel.HayErrorDeContrasena):
                // Borde lacre en el campo mientras se muestra el error.
                Tokens.Enlazar(MarcoContrasena, Border.StrokeProperty, _vm!.HayErrorDeContrasena ? "lacre" : "grafito-suave");
                break;
            default:
                break;
        }
    }
}
