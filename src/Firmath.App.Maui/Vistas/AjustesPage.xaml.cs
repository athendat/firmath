// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Ajustes;

namespace Firmath.App.Maui.Vistas;

/// <summary>Ajustes. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class AjustesPage : ContentPage
{
    private AjustesViewModel? _modelo;

    public AjustesPage()
    {
        InitializeComponent();
        BindingContextChanged += (_, _) => AlCambiarElContexto();
        Loaded += (_, _) => Application.Current!.RequestedThemeChanged += AlCambiarElTema;
        Unloaded += (_, _) => Application.Current!.RequestedThemeChanged -= AlCambiarElTema;
    }

    private void AlCambiarElContexto()
    {
        if (_modelo is not null)
        {
            _modelo.PropertyChanged -= AlCambiarUnaPropiedad;
        }

        _modelo = BindingContext as AjustesViewModel;
        if (_modelo is not null)
        {
            _modelo.PropertyChanged += AlCambiarUnaPropiedad;
        }

        PintarOpcionesDeTema();
    }

    private void AlCambiarUnaPropiedad(object? remitente, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AjustesViewModel.EsClaro) or nameof(AjustesViewModel.EsOscuro)
            or nameof(AjustesViewModel.EsDelSistema))
        {
            PintarOpcionesDeTema();
        }
    }

    // La opción elegida va en tinta, con el texto sobre-tinta y en negrita; las demás, con lo del estilo. Se pone aquí
    // y no con DataTrigger porque al soltarse un trigger MAUI devuelve el color que tenía al activarse, del tema
    // anterior, y el texto quedaba con ese color tras cambiar de tema en caliente.
    private void PintarOpcionesDeTema()
    {
        if (_modelo is null)
        {
            return;
        }

        PintarOpcion(BotonClaro, _modelo.EsClaro);
        PintarOpcion(BotonOscuro, _modelo.EsOscuro);
        PintarOpcion(BotonDelSistema, _modelo.EsDelSistema);
    }

    private static void PintarOpcion(Button boton, bool elegida)
    {
        if (elegida)
        {
            // Un valor puesto a mano gana a uno dinámico: se quita el Transparent de cuando no estaba elegida.
            boton.ClearValue(VisualElement.BackgroundColorProperty);
            boton.SetDynamicResource(VisualElement.BackgroundColorProperty, "tinta");
            boton.SetDynamicResource(Button.TextColorProperty, "sobre-tinta");
            boton.FontAttributes = FontAttributes.Bold;
        }
        else
        {
            // Los mismos valores que el estilo opcion-de-tema (ClearValue no quita lo puesto con SetDynamicResource).
            boton.RemoveDynamicResource(VisualElement.BackgroundColorProperty);
            boton.BackgroundColor = Colors.Transparent;
            boton.SetDynamicResource(Button.TextColorProperty, "grafito");
            boton.FontAttributes = FontAttributes.None;
        }
    }

    // Tras cambiar el tema en caliente, el carril y la bolita apagados de Android se quedaban con lo del tema anterior.
    private void AlCambiarElTema(object? remitente, AppThemeChangedEventArgs e) =>
        Dispatcher.Dispatch(RefrescarInterruptores);

    private void RefrescarInterruptores()
    {
        RefrescarInterruptor(InterruptorRecordarColocacion);
        RefrescarInterruptor(InterruptorComprobarEnLinea);
        RefrescarInterruptor(InterruptorAnadirSelloDeTiempo);
    }

    private static void RefrescarInterruptor(Switch interruptor)
    {
        // Soltar y volver a poner el color obliga a MAUI a repintar el interruptor con el color del tema nuevo.
        interruptor.RemoveDynamicResource(Switch.OnColorProperty);
        interruptor.ClearValue(Switch.OnColorProperty);
        interruptor.SetDynamicResource(Switch.OnColorProperty, "tinta");
        RefrescarInterruptorEnLaPlataforma(interruptor);
    }

    static partial void RefrescarInterruptorEnLaPlataforma(Switch interruptor);
}
