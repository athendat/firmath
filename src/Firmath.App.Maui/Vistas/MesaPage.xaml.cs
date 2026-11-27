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

    // Mismo umbral que el riel de BarraDeSecciones: desde ese ancho, dos columnas (lienzo A6c).
    private const double AnchoDeDosColumnas = BarraDeSecciones.AnchoDelRiel;
    private bool? _dosColumnas;

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        var dosColumnas = width >= AnchoDeDosColumnas;
        if (dosColumnas == _dosColumnas)
        {
            return;
        }

        _dosColumnas = dosColumnas;
        if (dosColumnas)
        {
            Contenido.Padding = new Thickness(40, 28);
            Contenido.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)];
            Grid.SetRow(ColumnaRecientes, 0);
            Grid.SetColumn(ColumnaRecientes, 1);
            ColumnaRecientes.Padding = new Thickness(0, 84, 0, 0);
        }
        else
        {
            Contenido.Padding = new Thickness(16, 16, 16, 20);
            Contenido.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
            Grid.SetRow(ColumnaRecientes, 1);
            Grid.SetColumn(ColumnaRecientes, 0);
            ColumnaRecientes.Padding = new Thickness(0);
        }
    }

    // Al volver de Mis certificados o de Importar, la tarjeta del certificado puede haber cambiado.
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
