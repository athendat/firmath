// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Colocar;

using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Colocar. Recibe su ViewModel como parámetro de navegación. Aquí solo se traducen el ratón y el teclado a
/// posiciones sobre la hoja (que ya mide en puntos de la página); las reglas están en el ViewModel.
/// </summary>
public sealed partial class ColocarPage : Page
{
    /// <summary>Lo que mueve una flecha, en puntos; con Mayús, diez veces más.</summary>
    private const double Paso = 1;

    /// <summary>Lo que crece o encoge el ancho con + y −, en puntos; con Mayús, cinco veces más.</summary>
    private const double PasoDeTamano = 4;

    private const VirtualKey TeclaMas = (VirtualKey)187;
    private const VirtualKey TeclaMenos = (VirtualKey)189;

    private Point? _agarre;
    private EsquinaDelRecuadro? _esquina;

    public ColocarPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public ColocarViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (ColocarViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private Point EnLaHoja(PointerRoutedEventArgs e) => e.GetCurrentPoint(Hoja).Position;

    // ----- Páginas -----

    private void Miniatura_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: int numero })
        {
            ViewModel.SeleccionarPaginaCommand.Execute(numero);
        }
    }

    // ----- Poner la apariencia -----

    private void Hoja_Tapped(object sender, TappedRoutedEventArgs e)
    {
        var punto = e.GetPosition(Hoja);
        ViewModel.ColocarEn(punto.X, punto.Y);
        Superficie.Focus(FocusState.Pointer);
    }

    private void Recuadro_Tapped(object sender, TappedRoutedEventArgs e) => e.Handled = true;

    // ----- Arrastrar el recuadro -----

    private void Recuadro_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var punto = EnLaHoja(e);
        _agarre = new Point(punto.X - ViewModel.RecuadroX, punto.Y - ViewModel.RecuadroY);
        Recuadro.CapturePointer(e.Pointer);
        Superficie.Focus(FocusState.Pointer);
        e.Handled = true;
    }

    private void Recuadro_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_agarre is { } agarre)
        {
            var punto = EnLaHoja(e);
            ViewModel.MoverA(punto.X - agarre.X, punto.Y - agarre.Y);
            e.Handled = true;
        }
    }

    private void Recuadro_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _agarre = null;
        Recuadro.ReleasePointerCapture(e.Pointer);
    }

    // ----- Cambiar el tamaño desde una esquina -----

    private void Esquina_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string nombre } esquina && Enum.TryParse<EsquinaDelRecuadro>(nombre, out var cual))
        {
            _esquina = cual;
            esquina.CapturePointer(e.Pointer);
            e.Handled = true;
        }
    }

    private void Esquina_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_esquina is { } esquina)
        {
            var punto = EnLaHoja(e);
            ViewModel.ArrastrarEsquina(esquina, punto.X, punto.Y);
            e.Handled = true;
        }
    }

    private void Esquina_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _esquina = null;
        ((UIElement)sender).ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    // ----- Teclado -----

    private void Superficie_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        var mayus = Pulsada(VirtualKey.Shift);
        var ctrl = Pulsada(VirtualKey.Control);
        var paso = mayus ? Paso * 10 : Paso;
        var tamano = mayus ? PasoDeTamano * 5 : PasoDeTamano;
        switch (e.Key)
        {
            case VirtualKey.Enter or VirtualKey.Space when !ViewModel.RecuadroVisible:
                ViewModel.ColocarEnElCentro();
                break;
            case VirtualKey.Left or VirtualKey.Down when ctrl:
                ViewModel.CambiarTamano(-tamano);
                break;
            case VirtualKey.Right or VirtualKey.Up when ctrl:
                ViewModel.CambiarTamano(tamano);
                break;
            case VirtualKey.Left:
                ViewModel.Mover(-paso, 0);
                break;
            case VirtualKey.Right:
                ViewModel.Mover(paso, 0);
                break;
            case VirtualKey.Up:
                ViewModel.Mover(0, -paso);
                break;
            case VirtualKey.Down:
                ViewModel.Mover(0, paso);
                break;
            case VirtualKey.Add or TeclaMas:
                ViewModel.CambiarTamano(tamano);
                break;
            case VirtualKey.Subtract or TeclaMenos:
                ViewModel.CambiarTamano(-tamano);
                break;
            case VirtualKey.Delete when ViewModel.HayRecuadro:
                ViewModel.QuitarCommand.Execute(null);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private static bool Pulsada(VirtualKey tecla) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(tecla).HasFlag(CoreVirtualKeyStates.Down);

    // ----- Ver firmas (el enlace dentro del aviso) -----

    private void VerFirmas_Click(Microsoft.UI.Xaml.Documents.Hyperlink sender, Microsoft.UI.Xaml.Documents.HyperlinkClickEventArgs args) =>
        ViewModel.VerFirmasCommand.Execute(null);
}
