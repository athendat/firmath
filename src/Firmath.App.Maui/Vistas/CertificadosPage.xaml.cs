// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Certificados;

using Microsoft.Maui;

namespace Firmath.App.Maui.Vistas;

/// <summary>Mis certificados. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class CertificadosPage : ContentPage
{
    private CertificadosViewModel? _vm;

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

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null)
        {
            _vm.PropertyChanged -= AlCambiarVm;
        }

        _vm = BindingContext as CertificadosViewModel;
        if (_vm is not null)
        {
            _vm.PropertyChanged += AlCambiarVm;
        }
    }

    /// <summary>Al abrirse una confirmación, el foco va a su «Cancelar» (se despacha: el botón aún se está mostrando).</summary>
    private void AlCambiarVm(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CertificadosViewModel.HuellaPendienteDeQuitar)
            && _vm?.HuellaPendienteDeQuitar is { } huella)
        {
            Dispatcher.Dispatch(() => EnfocarCancelar(huella));
        }
    }

    private void EnfocarCancelar(string huella)
    {
        if (_vm is null)
        {
            return;
        }

        var indice = -1;
        for (var i = 0; i < _vm.Certificados.Count; i++)
        {
            if (_vm.Certificados[i].Huella == huella)
            {
                indice = i;
                break;
            }
        }

        if (indice >= 0 && indice < Filas.Children.Count
            && Filas.Children[indice] is IVisualTreeElement fila
            && BuscarBoton(fila, "CancelarQuitar") is { } cancelar)
        {
            cancelar.Focus();
        }
    }

    /// <summary>Busca, en el árbol visual de una fila, el botón con ese AutomationId.</summary>
    private static Button? BuscarBoton(IVisualTreeElement raiz, string automationId)
    {
        foreach (var hijo in raiz.GetVisualChildren())
        {
            if (hijo is Button boton && boton.AutomationId == automationId)
            {
                return boton;
            }

            if (BuscarBoton(hijo, automationId) is { } encontrado)
            {
                return encontrado;
            }
        }

        return null;
    }
}
