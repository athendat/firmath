// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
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

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        ViewModel.ConfirmacionCancelada += ViewModel_ConfirmacionCancelada;

        // Al volver de Importar hay certificados nuevos.
        ViewModel.Actualizar();
        base.OnNavigatedTo(e);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        ViewModel.ConfirmacionCancelada -= ViewModel_ConfirmacionCancelada;
        base.OnNavigatedFrom(e);
    }

    /// <summary>Al abrirse una confirmación, el foco va a su «Cancelar». Se encola: el ViewModel avisa antes de mostrar los botones.</summary>
    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CertificadosViewModel.HuellaPendienteDeQuitar)
            && ViewModel.HuellaPendienteDeQuitar is { } huella)
        {
            var indice = IndiceDe(huella);
            DispatcherQueue.TryEnqueue(() => EnfocarBoton(indice, "BotonCancelarQuitar"));
        }
    }

    /// <summary>
    /// Cancelar, Esc o Atrás cerraron la confirmación sin quitar: el foco vuelve a «Quitar» de su fila. Lo mismo para Esc y Atrás
    /// porque la ventana los resuelve en el ViewModel (<see cref="CertificadosViewModel.AlPulsarAtras"/>).
    /// </summary>
    private void ViewModel_ConfirmacionCancelada(object? sender, ConfirmacionCanceladaEventArgs e)
    {
        var indice = IndiceDe(e.Huella);
        DispatcherQueue.TryEnqueue(() => EnfocarBoton(indice, "BotonQuitar"));
    }

    /// <summary>
    /// Quita la fila confirmada y lleva el foco a la siguiente fila, o a la anterior si era la última; si ya no queda ninguna,
    /// a «Añadir certificado». Si el almacén falla, la fila sigue y el foco vuelve a su «Quitar».
    /// </summary>
    private void AlConfirmarQuitar(object sender, RoutedEventArgs e)
    {
        var indice = IndiceDeBoton((DependencyObject)sender);
        if (indice < 0)
        {
            return;
        }

        ViewModel.Certificados[indice].ConfirmarQuitarCommand.Execute(null);
        // Prioridad baja: tras el ajuste de diseño, cuando el ItemsRepeater ya ha creado las filas nuevas.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => EnfocarTrasQuitar(indice));
    }

    /// <summary>La fila que contiene el botón. No se usa DataContext: el ItemsRepeater no lo garantiza en la plantilla.</summary>
    private int IndiceDeBoton(DependencyObject boton)
    {
        for (var i = 0; i < ViewModel.Certificados.Count; i++)
        {
            if (Lista.TryGetElement(i) is { } fila && EsDescendiente(boton, fila))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool EsDescendiente(DependencyObject hijo, DependencyObject ancestro)
    {
        for (DependencyObject? actual = hijo; actual is not null; actual = VisualTreeHelper.GetParent(actual))
        {
            if (ReferenceEquals(actual, ancestro))
            {
                return true;
            }
        }

        return false;
    }

    private void EnfocarTrasQuitar(int indice)
    {
        var total = ViewModel.Certificados.Count;
        if (total == 0)
        {
            BotonAnadir.Focus(FocusState.Keyboard);
            return;
        }

        // Si la fila aún no está lista, el foco va a «Añadir certificado» en lugar de quedarse en ninguna parte.
        if (!EnfocarBoton(Math.Min(indice, total - 1), "BotonQuitar"))
        {
            BotonAnadir.Focus(FocusState.Keyboard);
        }
    }

    private int IndiceDe(string huella)
    {
        for (var i = 0; i < ViewModel.Certificados.Count; i++)
        {
            if (ViewModel.Certificados[i].Huella == huella)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Enfoca, por teclado, el botón con ese nombre dentro de la fila de ese índice. Devuelve si lo consiguió.</summary>
    private bool EnfocarBoton(int indice, string nombreDelBoton)
    {
        return indice >= 0
            && Lista.TryGetElement(indice) is FrameworkElement fila
            && fila.FindName(nombreDelBoton) is Control boton
            && boton.Focus(FocusState.Keyboard);
    }
}
