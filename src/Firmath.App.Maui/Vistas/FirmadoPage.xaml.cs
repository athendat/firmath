// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Servicios;

namespace Firmath.App.Maui.Vistas;

/// <summary>
/// Firmado. Al aparecer, el sello cae (0,45 s tras 0,9 s) y el texto y las acciones suben (0,3 s tras 1,2 s).
/// Con "Quitar animaciones" de Android todo aparece directamente en su sitio.
/// </summary>
public partial class FirmadoPage : ContentPage
{
    private readonly Movimiento _movimiento;

    public FirmadoPage(Movimiento movimiento)
    {
        _movimiento = movimiento;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_movimiento.Reducido)
        {
            return;
        }

        Sello.Opacity = 0;
        Sello.Scale = 1.25;
        Contenido.Opacity = 0;
        Acciones.Opacity = 0;
        Contenido.TranslationY = 8;
        Acciones.TranslationY = 8;

        await Task.Delay(900).ConfigureAwait(true);
        await Task.WhenAll(Sello.FadeToAsync(1, 450), Sello.ScaleToAsync(1, 450, Easing.CubicOut)).ConfigureAwait(true);
        await Task.WhenAll(
            Contenido.FadeToAsync(1, 300),
            Contenido.TranslateToAsync(0, 0, 300, Easing.CubicOut),
            Acciones.FadeToAsync(1, 300),
            Acciones.TranslateToAsync(0, 0, 300, Easing.CubicOut)).ConfigureAwait(true);
    }
}
