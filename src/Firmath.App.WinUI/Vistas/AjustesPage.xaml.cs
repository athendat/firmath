// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

using Windows.System;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Ajustes. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class AjustesPage : Page
{
    public AjustesPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public AjustesViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (AjustesViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    /// <summary>Un segmento queda marcado, con el ratón o con las flechas: se aplica y se guarda al instante.</summary>
    private void TemaMarcado(object sender, RoutedEventArgs e)
    {
        switch (((RadioButton)sender).Tag)
        {
            case "Claro": ViewModel.ElegirClaroCommand.Execute(null); break;
            case "Oscuro": ViewModel.ElegirOscuroCommand.Execute(null); break;
            default: ViewModel.ElegirComoWindowsCommand.Execute(null); break;
        }
    }

    /// <summary>Con las flechas, el control segmentado pasa al segmento vecino y lo elige (sin dar la vuelta).</summary>
    private void TemaTecla(object sender, KeyRoutedEventArgs e)
    {
        var paso = e.Key switch
        {
            VirtualKey.Left or VirtualKey.Up => -1,
            VirtualKey.Right or VirtualKey.Down => 1,
            _ => 0,
        };
        if (paso == 0 || e.OriginalSource is not RadioButton actual || sender is not Panel segmentos)
        {
            return;
        }

        var destino = segmentos.Children.IndexOf(actual) + paso;
        if (destino >= 0 && destino < segmentos.Children.Count && segmentos.Children[destino] is RadioButton siguiente)
        {
            siguiente.Focus(FocusState.Keyboard);
            siguiente.IsChecked = true;
        }

        e.Handled = true;
    }
}
