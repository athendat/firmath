using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Firmath.App.WinUI;

/// <summary>
/// Ventana principal: barra de título propia, Mica teñido con papel (papel liso en Windows 10) y
/// el Frame donde se navega entre pantallas.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly PapelMicaBackdrop? _mica;

    public MainWindow()
    {
        InitializeComponent();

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
