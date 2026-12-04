// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.App.Maui.Temas;
using Firmath.Presentation.Importar;

namespace Firmath.App.Maui.Vistas;

/// <summary>Importar certificado. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class ImportarCertificadoPage : ContentPage
{
    private ImportarCertificadoViewModel? _vm;

    public ImportarCertificadoPage()
    {
        InitializeComponent();
        Loaded += AlCargar;
    }

    // Un certificado recibido de fuera llega con la fase ya en «escribir la contraseña»: el cambio de propiedad ocurrió
    // antes de que la página existiera, así que el foco se pone al cargarla.
    private void AlCargar(object? sender, EventArgs e)
    {
        if (_vm is { MuestraContrasena: true })
        {
            CampoContrasena.Focus();
        }
    }

    // Tocar el texto marca o desmarca la casilla.
    private void AlTocarRecordar(object? sender, TappedEventArgs e) => CasillaRecordar.IsChecked = !CasillaRecordar.IsChecked;

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null)
        {
            _vm.PropertyChanged -= AlCambiar;
        }

        _vm = BindingContext as ImportarCertificadoViewModel;
        if (_vm is not null)
        {
            _vm.PropertyChanged += AlCambiar;
        }
    }

    private void AlCambiar(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ImportarCertificadoViewModel.EnfocarContrasena) when _vm!.EnfocarContrasena:
                CampoContrasena.Focus();
                _vm.EnfocarContrasena = false;
                break;
            case nameof(ImportarCertificadoViewModel.HayErrorDeContrasena):
                // Borde lacre en el campo mientras se muestra el error.
                Tokens.Enlazar(MarcoContrasena, Border.StrokeProperty, _vm!.HayErrorDeContrasena ? "lacre" : "grafito-suave");
                break;
            case nameof(ImportarCertificadoViewModel.MuestraContrasena) when _vm!.MuestraContrasena:
                CampoContrasena.Focus();
                break;
            case nameof(ImportarCertificadoViewModel.MuestraTarjeta) when _vm!.MuestraTarjeta:
                // Certificado listo: el campo desaparece, pero el teclado seguía abierto y tapaba "Continuar".
                CampoContrasena.Unfocus();
                _ = CampoContrasena.HideSoftInputAsync(CancellationToken.None);
                break;
            default:
                break;
        }
    }
}
