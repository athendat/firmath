// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.WinUI.Servicios;
using Firmath.App.WinUI.Vistas;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

using Windows.System;
using Windows.UI.Core;

namespace Firmath.App.WinUI;

/// <summary>
/// Ventana principal: el splash como capa mientras la app se inicializa, barra de título propia, el material de Papel (Mica teñido
/// con papel; en Windows 10, el fondo sólido), la barra lateral con los destinos de primer nivel y el Frame donde se navega entre
/// pantallas. El tema lo decide el interruptor de la raíz (<see cref="AplicarTema"/>); lo que no es XAML sigue a
/// <c>ActualThemeChanged</c> de la raíz (#53).
/// </summary>
public sealed partial class MainWindow : Window
{
    // Mientras la ventana marca el destino actual, la selección no es una elección del usuario.
    private bool _marcando;

    public MainWindow(TarjetaDelCertificado tarjetaDelCertificado)
    {
        TarjetaDelCertificado = tarjetaDelCertificado;
        InitializeComponent();

        // Las teclas y el botón lateral de «Atrás» se atienden en la raíz, con el foco donde esté. Se reciben también los ya
        // tratados, para poder elegir cada caso en AlPulsarTecla.
        Raiz.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(AlPulsarTecla), handledEventsToo: true);
        Raiz.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(AlPulsarRaton), handledEventsToo: true);

        // Mientras se ve el splash, solo se ve el splash.
        Cabecera.Opacity = 0;
        Barra.Opacity = 0;

        PrepararLaBarra();

        // En modo compacto, la tarjeta se queda con su icono: el texto se oculta.
        Barra.DisplayModeChanged += (_, args) => AplicarModoDeLaTarjeta(args.DisplayMode);
        Barra.Loaded += (_, _) => AplicarModoDeLaTarjeta(Barra.DisplayMode);

        // En el constructor, para que no se vea un instante la barra del sistema.
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraDeTitulo);
        AppWindow.SetIcon("Assets/AppIcon.ico");

        // El material es el Mica de Papel; su tinte sigue al esquema actual (PapelMicaBackdrop).
        if (PapelMicaBackdrop.Disponible)
        {
            Raiz.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            SystemBackdrop = new PapelMicaBackdrop();
        }

        // La barra de título sigue al esquema actual, también cuando cambia con la ventana abierta.
        Raiz.ActualThemeChanged += (_, _) => AplicarEsquemaALaBarra();
        Raiz.Loaded += (_, _) => AplicarEsquemaALaBarra();
        AplicarEsquemaALaBarra();
    }

    /// <summary>
    /// Aplica el tema a la ventana. Es el único interruptor: <c>RequestedTheme</c> de la raíz (Claro → Light, Oscuro → Dark,
    /// Sistema → Default). Nada más se reasigna al cambiar de tema; el resto reacciona a <c>ActualThemeChanged</c> (#53).
    /// </summary>
    internal void AplicarTema(Tema tema) => Raiz.RequestedTheme = tema switch
    {
        Tema.Claro => ElementTheme.Light,
        Tema.Oscuro => ElementTheme.Dark,
        _ => ElementTheme.Default,
    };

    /// <summary>La barra de título toma el esquema que la raíz muestra en este momento.</summary>
    private void AplicarEsquemaALaBarra() =>
        AppWindow.TitleBar.PreferredTheme = Raiz.ActualTheme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;

    /// <summary>
    /// Esc, Alt+Izquierda y la tecla Atrás son «atrás»: primero lo que la pantalla visible consume (una confirmación abierta, como en
    /// Android), y luego volver desde Verificar abierto desde Colocar. Esc y Alt+Izquierda no roban una tecla que otro control ya trató
    /// (un cuadro de texto o un menú abierto con Esc); la tecla Atrás siempre se atiende.
    /// </summary>
    private void AlPulsarTecla(object sender, KeyRoutedEventArgs e)
    {
        var atras = e.Key is VirtualKey.GoBack or VirtualKey.Escape
            || (e.Key == VirtualKey.Left && Pulsada(VirtualKey.Menu));
        if (!atras || (e.Handled && e.Key != VirtualKey.GoBack))
        {
            return;
        }

        if (App.Services.GetRequiredService<INavigationService>().ConsumirAtras() || VolverDeVerificar())
        {
            e.Handled = true;
        }
    }

    /// <summary>El botón lateral «Atrás» del ratón hace lo mismo que la tecla Atrás.</summary>
    private void AlPulsarRaton(object sender, PointerRoutedEventArgs e)
    {
        if (!e.Handled && e.GetCurrentPoint(Raiz).Properties.IsXButton1Pressed && VolverDeVerificar())
        {
            e.Handled = true;
        }
    }

    /// <summary>Si la pantalla visible es Verificar abierto desde Colocar, vuelve allí. Devuelve si lo hizo.</summary>
    private bool VolverDeVerificar()
    {
        if (Marco.Content is VerificarPage { ViewModel: { } vm } && vm.AtrasCommand.CanExecute(null))
        {
            vm.AtrasCommand.Execute(null);
            return true;
        }

        return false;
    }

    private static bool Pulsada(VirtualKey tecla) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(tecla).HasFlag(CoreVirtualKeyStates.Down);

    /// <summary>La tarjeta del certificado predeterminado, al pie de la barra.</summary>
    public TarjetaDelCertificado TarjetaDelCertificado { get; }

    /// <summary>El Frame de las pantallas.</summary>
    internal Frame Marco => RootFrame;

    /// <summary>La capa del splash.</summary>
    internal CapaDelSplash CapaDelSplash => Splash;

    /// <summary>El usuario eligió un destino en la barra lateral (con el ratón, o con el teclado y Enter).</summary>
    internal event EventHandler<DestinoPrincipal>? DestinoElegido;

    /// <summary>
    /// Muestra u oculta la barra lateral y marca el destino actual. La navegación lo llama tras cada cambio de pantalla.
    /// </summary>
    internal void MostrarBarra(bool visible, DestinoPrincipal? actual)
    {
        Barra.IsPaneVisible = visible;
        _marcando = true;
        try
        {
            Barra.SelectedItem = actual is { } destino ? ElementoDe(destino) : null;
        }
        finally
        {
            _marcando = false;
        }
    }

    /// <summary>
    /// Funde el splash con la pantalla inicial: la capa sale mientras la cabecera y el Frame entran, en la misma ventana. Con
    /// «Efectos de animación» desactivado, el cambio es directo. Al terminar, la capa deja de existir.
    /// </summary>
    internal async Task OcultarSplashAsync(bool animar)
    {
        const int ms = 300;
        await Task.WhenAll(
            CapaDelSplash.Fundir(Splash, 0, animar, ms),
            CapaDelSplash.Fundir(Cabecera, 1, animar, ms),
            CapaDelSplash.Fundir(Barra, 1, animar, ms)).ConfigureAwait(true);
        Raiz.Children.Remove(Splash);
    }

    /// <summary>Pone a cada destino su nombre, y a la barra el suyo para el lector de pantalla.</summary>
    private void PrepararLaBarra()
    {
        foreach (var destino in Enum.GetValues<DestinoPrincipal>())
        {
            ElementoDe(destino).Content = TextosDeLaBarra.De(destino);
        }

        // La lista de destinos se anuncia como la navegación de secciones (un punto de referencia de navegación), no la
        // NavigationView entera, que también contiene la pantalla.
        Barra.Loaded += (_, _) =>
        {
            if (Descendiente(Barra, "MenuItemsHost") is { } lista)
            {
                AutomationProperties.SetName(lista, TextosDeLaBarra.Secciones);
                AutomationProperties.SetLandmarkType(lista, AutomationLandmarkType.Navigation);
            }
        };
    }

    // En compacto, la barra tiene 48 px: la tarjeta deja solo el icono, con poco margen y relleno para que quepa.
    private void AplicarModoDeLaTarjeta(NavigationViewDisplayMode modo)
    {
        var compacto = modo is NavigationViewDisplayMode.Compact or NavigationViewDisplayMode.Minimal;
        TextoDeLaTarjeta.Visibility = compacto ? Visibility.Collapsed : Visibility.Visible;
        BotonDeLaTarjeta.Margin = compacto ? new Thickness(4, 4, 4, 8) : new Thickness(8, 8, 8, 12);
        BotonDeLaTarjeta.Padding = compacto ? new Thickness(0, 8, 0, 8) : new Thickness(10, 8, 10, 8);
    }

    private NavigationViewItem ElementoDe(DestinoPrincipal destino) => destino switch
    {
        DestinoPrincipal.Firmar => DestinoFirmar,
        DestinoPrincipal.Verificar => DestinoVerificar,
        DestinoPrincipal.MisCertificados => DestinoMisCertificados,
        DestinoPrincipal.Ajustes => DestinoAjustes,
        _ => throw new ArgumentOutOfRangeException(nameof(destino), destino, null),
    };

    private void AlElegirDestino(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        // El elegido va en negrita, como en el diseño, también cuando lo marca la navegación.
        foreach (var destino in Enum.GetValues<DestinoPrincipal>())
        {
            var elemento = ElementoDe(destino);
            elemento.FontWeight = ReferenceEquals(elemento, args.SelectedItem) ? FontWeights.SemiBold : FontWeights.Normal;
        }

        // El destino se reconoce por su elemento: así ningún valor de .NET tiene que viajar por XAML.
        if (_marcando || args.SelectedItem is not NavigationViewItem elegido)
        {
            return;
        }

        foreach (var destino in Enum.GetValues<DestinoPrincipal>())
        {
            if (ReferenceEquals(ElementoDe(destino), elegido))
            {
                DestinoElegido?.Invoke(this, destino);
                return;
            }
        }
    }

    private static FrameworkElement? Descendiente(DependencyObject raiz, string nombre)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(raiz); i++)
        {
            var hijo = VisualTreeHelper.GetChild(raiz, i);
            if (hijo is FrameworkElement { Name: var n } elemento && n == nombre)
            {
                return elemento;
            }

            if (Descendiente(hijo, nombre) is { } encontrado)
            {
                return encontrado;
            }
        }

        return null;
    }
}
