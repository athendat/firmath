// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Controles;

/// <summary>
/// Un chip que se marca y se desmarca tocándolo, sin casilla. Cambia de fondo y de borde al marcarse.
/// En Android, TalkBack lo anuncia como casilla marcada o
/// no marcada.
/// </summary>
public sealed partial class ChipMarcable : Border
{
    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(ChipMarcable), false, BindingMode.TwoWay,
        propertyChanged: (chip, _, _) => ((ChipMarcable)chip).AlCambiarElEstado());

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(ChipMarcable), string.Empty,
        propertyChanged: (chip, _, texto) => SemanticProperties.SetDescription((ChipMarcable)chip, (string)texto));

    public ChipMarcable()
    {
        var etiqueta = new Label { FontSize = 14, VerticalOptions = LayoutOptions.Center };
        etiqueta.SetBinding(Label.TextProperty, new Binding(nameof(Text), source: this));
        Content = etiqueta;

        var toque = new TapGestureRecognizer();
        toque.Tapped += (_, _) => IsChecked = !IsChecked;
        GestureRecognizers.Add(toque);

        AplicarColores();

        HandlerChanged += (_, _) => AlCambiarElHandler();
    }

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    partial void AlCambiarElEstadoEnLaPlataforma();

    private void AlCambiarElEstado()
    {
        AplicarColores();
        AlCambiarElEstadoEnLaPlataforma();
    }

    // Marcado: fondo tinta lavada y borde tinta. Desmarcado: fondo papel-hoja y borde grafito suave.
    private void AplicarColores()
    {
        this.SetDynamicResource(BackgroundColorProperty, IsChecked ? "tinta-lavada" : "papel-hoja");
        this.SetDynamicResource(StrokeProperty, IsChecked ? "tinta" : "grafito-suave");
    }

    partial void AlCambiarElHandlerEnLaPlataforma();

    private void AlCambiarElHandler() => AlCambiarElHandlerEnLaPlataforma();
}
