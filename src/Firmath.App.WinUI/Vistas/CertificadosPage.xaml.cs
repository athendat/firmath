// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

using Windows.System;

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
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        ViewModel.Actualizar();
        base.OnNavigatedTo(e);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        base.OnNavigatedFrom(e);
    }

    /// <summary>La fila con la confirmación abierta (o la última que la tuvo, para devolverle el foco al cancelar).</summary>
    private string? _huellaDeLaConfirmacion;

    /// <summary>
    /// Al abrir la confirmación, el foco va a «Cancelar» de esa fila; al cerrarla sin quitar (cancelar, Esc), vuelve a «Quitar».
    /// Se encola porque el ViewModel avisa antes de mostrar/ocultar los botones de la fila.
    /// </summary>
    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CertificadosViewModel.HuellaPendienteDeQuitar))
        {
            return;
        }

        var huella = ViewModel.HuellaPendienteDeQuitar;
        if (huella is not null)
        {
            DispatcherQueue.TryEnqueue(() => EnfocarEnFila(huella, "BotonCancelarQuitar"));
        }
        else if (_huellaDeLaConfirmacion is { } anterior)
        {
            DispatcherQueue.TryEnqueue(() => EnfocarEnFila(anterior, "BotonQuitar"));
        }

        _huellaDeLaConfirmacion = huella;
    }

    /// <summary>Enfoca, por teclado, el botón con ese nombre dentro de la fila de la huella indicada, si está visible.</summary>
    private void EnfocarEnFila(string huella, string nombreDelBoton)
    {
        for (var i = 0; i < ViewModel.Certificados.Count; i++)
        {
            if (ViewModel.Certificados[i].Huella == huella)
            {
                if (Lista.TryGetElement(i) is FrameworkElement fila && fila.FindName(nombreDelBoton) is Control boton)
                {
                    boton.Focus(FocusState.Keyboard);
                }

                return;
            }
        }
    }

    /// <summary>Esc cierra la confirmación abierta sin quitar nada. Si no hay ninguna, Esc sigue su curso (la ventana lo ignora aquí).</summary>
    private void AlPulsarTecla(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape && !e.Handled && ViewModel.AlPulsarAtras())
        {
            e.Handled = true;
        }
    }
}
