// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.WinUI.Servicios;
using Firmath.Presentation.Firmado;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

using Windows.UI;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Firmado. Recibe su ViewModel como parámetro de navegación. La tinta se seca y el sello cae salvo que
/// Windows pida reducir movimiento: entonces la página aparece directamente en su estado final.
/// </summary>
public sealed partial class FirmadoPage : Page
{
    // Los tiempos del diseño (secado 1,4 s) se escalan al token dur-secado (0,9 s).
    private const double Escala = 0.9 / 1.4;

    public FirmadoPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public FirmadoViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (FirmadoViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (App.Services.GetRequiredService<Movimiento>().Reducido)
        {
            return;
        }

        var tintaSeca = ((SolidColorBrush)Trazo.Stroke).Color;
        // Papel real: la tinta fresca de la firma sobre la hoja; es la misma con cualquier tema (#55).
        var tintaFresca = new SolidColorBrush(Color.FromArgb(0xFF, 0x2F, 0x45, 0xB8));
        Trazo.Stroke = tintaFresca;
        Sello.Opacity = 0;
        Acciones.Opacity = 0;

        var historia = new Storyboard();
        historia.Children.Add(Animar(new ColorAnimation { From = tintaFresca.Color, To = tintaSeca }, tintaFresca, "Color", 0, 1.4));
        historia.Children.Add(Animar(new DoubleAnimation { From = 0, To = 1 }, Sello, "Opacity", 1.2, 0.45));
        historia.Children.Add(Animar(new DoubleAnimation { From = 1.25, To = 1 }, TransformacionDelSello, "ScaleX", 1.2, 0.45));
        historia.Children.Add(Animar(new DoubleAnimation { From = 1.25, To = 1 }, TransformacionDelSello, "ScaleY", 1.2, 0.45));
        historia.Children.Add(Animar(new DoubleAnimation { From = 0, To = 1 }, Acciones, "Opacity", 1.5, 0.3));
        historia.Children.Add(Animar(new DoubleAnimation { From = 8, To = 0 }, TransformacionDeAcciones, "TranslateY", 1.5, 0.3));
        historia.Begin();
    }

    private static Timeline Animar(Timeline animacion, DependencyObject destino, string propiedad, double retraso, double duracion)
    {
        animacion.BeginTime = TimeSpan.FromSeconds(retraso * Escala);
        animacion.Duration = TimeSpan.FromSeconds(duracion * Escala);
        if (animacion is DoubleAnimation numerica)
        {
            // Escala y traslación no se animan en el compositor.
            numerica.EnableDependentAnimation = true;
            numerica.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
        }
        else if (animacion is ColorAnimation color)
        {
            color.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
        }

        Storyboard.SetTarget(animacion, destino);
        Storyboard.SetTargetProperty(animacion, propiedad);
        return animacion;
    }
}
