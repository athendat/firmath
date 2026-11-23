// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.WinUI.Servicios;
using Firmath.Presentation.Bienvenida;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Bienvenida. Recibe su ViewModel como parámetro de navegación. La firma de la hoja se escribe sola,
/// salvo que Windows pida reducir movimiento: entonces aparece ya escrita.
/// </summary>
public sealed partial class BienvenidaPage : Page
{
    public BienvenidaPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public BienvenidaViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (BienvenidaViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (App.Services.GetRequiredService<Movimiento>().Reducido)
        {
            return;
        }

        // Los dos trazos de la firma, como en el diseño: 1,4 s tras 0,3 s de espera.
        var historia = new Storyboard();
        historia.Children.Add(Escribir(TrazoUno, 250));
        historia.Children.Add(Escribir(TrazoDos, 333));
        historia.Begin();
    }

    private static DoubleAnimation Escribir(Microsoft.UI.Xaml.Shapes.Path trazo, double desde)
    {
        // El dash se mide en grosores de trazo; con el desplazamiento al máximo no se ve nada.
        trazo.StrokeDashOffset = desde;
        var animacion = new DoubleAnimation
        {
            From = desde,
            To = 0,
            BeginTime = TimeSpan.FromSeconds(0.3),
            Duration = TimeSpan.FromSeconds(1.4),
            EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(animacion, trazo);
        Storyboard.SetTargetProperty(animacion, "StrokeDashOffset");
        return animacion;
    }
}
