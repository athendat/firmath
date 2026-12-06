// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// La cabecera común de las pantallas de la barra lateral: título, una línea opcional debajo y una acción opcional a la
/// derecha. Así el tamaño del título, la separación y la alineación de la acción se deciden en un solo sitio.
/// </summary>
public sealed partial class CabeceraDeSeccion : UserControl
{
    /// <summary>Propiedad de dependencia de <see cref="Titulo"/>.</summary>
    public static readonly DependencyProperty TituloProperty = DependencyProperty.Register(
        nameof(Titulo), typeof(string), typeof(CabeceraDeSeccion),
        new PropertyMetadata(string.Empty, (d, e) => ((CabeceraDeSeccion)d).TextoDelTitulo.Text = (string?)e.NewValue ?? string.Empty));

    /// <summary>Propiedad de dependencia de <see cref="Subtitulo"/>.</summary>
    public static readonly DependencyProperty SubtituloProperty = DependencyProperty.Register(
        nameof(Subtitulo), typeof(object), typeof(CabeceraDeSeccion),
        new PropertyMetadata(null, (d, e) => Poner(((CabeceraDeSeccion)d).LineaDelSubtitulo, e.NewValue)));

    /// <summary>Propiedad de dependencia de <see cref="Accion"/>.</summary>
    public static readonly DependencyProperty AccionProperty = DependencyProperty.Register(
        nameof(Accion), typeof(object), typeof(CabeceraDeSeccion),
        new PropertyMetadata(null, (d, e) => Poner(((CabeceraDeSeccion)d).LaAccion, e.NewValue)));

    public CabeceraDeSeccion()
    {
        InitializeComponent();
    }

    /// <summary>El título de la pantalla, en Fraunces de 34.</summary>
    public string Titulo
    {
        get => (string)GetValue(TituloProperty);
        set => SetValue(TituloProperty, value);
    }

    /// <summary>La línea bajo el título: un texto (en grafito suave) o un contenido propio. Vacía, no ocupa sitio.</summary>
    public object? Subtitulo
    {
        get => GetValue(SubtituloProperty);
        set => SetValue(SubtituloProperty, value);
    }

    /// <summary>La acción de la pantalla, a la derecha y alineada con la línea de abajo. Sin ella, no ocupa sitio.</summary>
    public object? Accion
    {
        get => GetValue(AccionProperty);
        set => SetValue(AccionProperty, value);
    }

    // Un texto vacío cuenta como ausente: así Verificar sin archivo no deja el hueco de la línea.
    private static void Poner(ContentPresenter destino, object? contenido)
    {
        destino.Content = contenido;
        destino.Visibility = contenido is null || contenido is string { Length: 0 } ? Visibility.Collapsed : Visibility.Visible;
    }
}
