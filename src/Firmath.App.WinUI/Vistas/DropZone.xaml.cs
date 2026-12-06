// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Windows.Input;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// La zona para soltar un archivo desde el Explorador o pulsarla y elegirlo. El aspecto (recuadro, icono, tipografía y
/// estados de ratón encima y de arrastre) y el comportamiento se deciden aquí, una sola vez; cada pantalla solo pone sus
/// textos, el comando que elige el archivo y qué hacer con el archivo soltado.
/// </summary>
public sealed partial class DropZone : UserControl
{
    /// <summary>El documento con la flecha hacia dentro (24×24), el icono por defecto.</summary>
    public const string DocumentIcon = "M6,3 L14,3 L18,7 L18,21 L6,21 Z M14,3 L14,7 L18,7 M12,10 L12,17 M9,14 L12,17 L15,14";

    /// <summary>Una imagen con montañas y sol (24×24), para la foto o el escaneo de la firma.</summary>
    public const string ImageIcon = "M4,5 L20,5 L20,19 L4,19 Z M4,16 L9,11 L13,15 L16,12 L20,16 M15,8 L16,8";

    /// <summary>Propiedad de dependencia de <see cref="Title"/>.</summary>
    public static readonly DependencyProperty TitleProperty = Text(nameof(Title), (z, v) => z.TitleText.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="DraggingTitle"/>.</summary>
    public static readonly DependencyProperty DraggingTitleProperty = Text(nameof(DraggingTitle), (z, v) => z.DraggingTitleText.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="Before"/>.</summary>
    public static readonly DependencyProperty BeforeProperty = Text(nameof(Before), (z, v) => z.BeforeRun.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="Link"/>.</summary>
    public static readonly DependencyProperty LinkProperty = Text(nameof(Link), (z, v) => z.LinkRun.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="After"/>.</summary>
    public static readonly DependencyProperty AfterProperty = Text(nameof(After), (z, v) => z.AfterRun.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="Note"/>.</summary>
    public static readonly DependencyProperty NoteProperty = Text(nameof(Note), (z, v) => z.NoteText.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="Selected"/>.</summary>
    public static readonly DependencyProperty SelectedProperty = Text(nameof(Selected), (z, v) => z.SelectedText.Text = v);

    /// <summary>Propiedad de dependencia de <see cref="IconData"/>.</summary>
    public static readonly DependencyProperty IconDataProperty = Text(nameof(IconData), (z, v) => z.SetIcon(v), DocumentIcon);

    /// <summary>Propiedad de dependencia de <see cref="ChooseCommand"/>.</summary>
    public static readonly DependencyProperty ChooseCommandProperty = DependencyProperty.Register(
        nameof(ChooseCommand), typeof(ICommand), typeof(DropZone), new PropertyMetadata(null));

    private bool _dragging;
    private bool _pointerOver;

    public DropZone()
    {
        InitializeComponent();
        SetIcon(DocumentIcon);
        Refresh();
    }

    /// <summary>Se ha soltado un archivo en la zona; el argumento es su ruta.</summary>
    public event EventHandler<string>? FileDropped;

    /// <summary>El título, en Fraunces de 22: «Arrastra aquí el PDF que quieres firmar».</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>El título mientras se arrastra un archivo encima: «Suéltalo para abrirlo».</summary>
    public string DraggingTitle
    {
        get => (string)GetValue(DraggingTitleProperty);
        set => SetValue(DraggingTitleProperty, value);
    }

    /// <summary>El texto antes del enlace, en grafito suave: «o ».</summary>
    public string Before
    {
        get => (string)GetValue(BeforeProperty);
        set => SetValue(BeforeProperty, value);
    }

    /// <summary>El enlace subrayado, en tinta: «elige un archivo». Sin enlace no se ve la línea.</summary>
    public string Link
    {
        get => (string)GetValue(LinkProperty);
        set => SetValue(LinkProperty, value);
    }

    /// <summary>El texto tras el enlace, en grafito suave: « · .p12 o .pfx».</summary>
    public string After
    {
        get => (string)GetValue(AfterProperty);
        set => SetValue(AfterProperty, value);
    }

    /// <summary>Una nota pequeña bajo la línea (los formatos admitidos). Vacía, no ocupa sitio.</summary>
    public string Note
    {
        get => (string)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    /// <summary>El archivo ya elegido, en tinta y negrita. Vacío, no ocupa sitio.</summary>
    public string Selected
    {
        get => (string)GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    /// <summary>El icono como datos de trazado sobre 24×24 (<see cref="DocumentIcon"/> o <see cref="ImageIcon"/>).</summary>
    public string IconData
    {
        get => (string)GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    /// <summary>El comando que abre el selector de archivos al pulsar la zona.</summary>
    public ICommand? ChooseCommand
    {
        get => (ICommand?)GetValue(ChooseCommandProperty);
        set => SetValue(ChooseCommandProperty, value);
    }

    private static DependencyProperty Text(string name, Action<DropZone, string> apply, string defaultValue = "") =>
        DependencyProperty.Register(
            name,
            typeof(string),
            typeof(DropZone),
            new PropertyMetadata(defaultValue, (d, e) =>
            {
                var zone = (DropZone)d;
                apply(zone, (string?)e.NewValue ?? string.Empty);
                zone.Refresh();
            }));

    private void SetIcon(string data) =>
        IconPath.Data = string.IsNullOrEmpty(data) ? null : (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), data);

    // Qué se ve según el estado y qué textos hay; el nombre accesible del botón es el título más la línea del enlace.
    private void Refresh()
    {
        IdleFrame.Visibility = Show(!_dragging && !_pointerOver);
        HoverFrame.Visibility = Show(!_dragging && _pointerOver);
        DraggingFrame.Visibility = Show(_dragging);
        TitleText.Visibility = Show(!_dragging);
        DraggingTitleText.Visibility = Show(_dragging);
        ChooseLine.Visibility = Show(!_dragging && !string.IsNullOrEmpty(LinkRun.Text));
        NoteText.Visibility = Show(!_dragging && !string.IsNullOrEmpty(NoteText.Text));
        SelectedText.Visibility = Show(!_dragging && !string.IsNullOrEmpty(SelectedText.Text));

        AutomationProperties.SetName(ChooseButton, TitleText.Text);
        AutomationProperties.SetHelpText(ChooseButton, string.Concat(BeforeRun.Text, LinkRun.Text, AfterRun.Text).Trim());
    }

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private void ChooseButton_Click(object sender, RoutedEventArgs e)
    {
        if (ChooseCommand is { } command && command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    private void Zone_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _pointerOver = true;
        Refresh();
    }

    private void Zone_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        _pointerOver = false;
        Refresh();
    }

    private void Zone_DragOver(object sender, DragEventArgs e)
    {
        if (ZonaDeArrastre.Aceptar(e) && !_dragging)
        {
            _dragging = true;
            Refresh();
        }
    }

    private void Zone_DragLeave(object sender, DragEventArgs e)
    {
        _dragging = false;
        Refresh();
    }

    private async void Zone_Drop(object sender, DragEventArgs e)
    {
        _dragging = false;
        Refresh();
        if (await ZonaDeArrastre.RutaSoltadaAsync(e) is { } path)
        {
            FileDropped?.Invoke(this, path);
        }
    }
}
