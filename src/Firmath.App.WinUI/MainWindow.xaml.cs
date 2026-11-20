using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Firmath.App.WinUI;

/// <summary>
/// Ventana principal: el splash como capa mientras la app se inicializa, barra de título propia, Mica teñido con papel (papel liso en Windows 10) y
/// el Frame donde se navega entre pantallas.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly PapelMicaBackdrop? _mica;

    public MainWindow()
    {
        InitializeComponent();

        // Mientras se ve el splash, solo se ve el splash.
        Cabecera.Opacity = 0;
        RootFrame.Opacity = 0;

        // En el constructor, para que no se vea un instante la barra del sistema.
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(BarraDeTitulo);
        AppWindow.SetIcon("Assets/AppIcon.ico");

        if (PapelMicaBackdrop.Disponible)
        {
            _mica = new PapelMicaBackdrop();
            SystemBackdrop = _mica;
            Raiz.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }

        Raiz.ActualThemeChanged += (_, _) => AlCambiarElTema();
        AlCambiarElTema();
    }

    /// <summary>El Frame de las pantallas.</summary>
    internal Frame Marco => RootFrame;

    /// <summary>La capa del splash.</summary>
    internal CapaDelSplash CapaDelSplash => Splash;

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
            CapaDelSplash.Fundir(RootFrame, 1, animar, ms)).ConfigureAwait(true);
        Raiz.Children.Remove(Splash);
    }

    /// <summary>Aplica el tema al contenido de la ventana (Default = el del sistema).</summary>
    internal void AplicarTema(ElementTheme tema)
    {
        Raiz.RequestedTheme = tema;
        AlCambiarElTema();
    }

    private void AlCambiarElTema()
    {
        var oscuro = Raiz.ActualTheme == ElementTheme.Dark;
        _mica?.AplicarTema(oscuro);
        AppWindow.TitleBar.PreferredTheme = Raiz.RequestedTheme switch
        {
            ElementTheme.Light => TitleBarTheme.Light,
            ElementTheme.Dark => TitleBarTheme.Dark,
            _ => TitleBarTheme.UseDefaultAppMode,
        };
    }
}
