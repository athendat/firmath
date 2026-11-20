using Firmath.App.WinUI.Servicios;
using Firmath.Presentation.Temas;

using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

using Windows.UI.ViewManagement;

namespace Firmath.App.WinUI;

/// <summary>
/// Ventana principal: el splash como capa mientras la app se inicializa, barra de título propia, el material del tema y el Frame donde se
/// navega entre pantallas. El material es Mica base sin tinte en Como Windows y Mica teñido con papel en Papel y Papel nocturno; en
/// Windows 10, el fondo sólido del tema.
/// </summary>
public sealed partial class MainWindow : Window
{
    // Se guarda para que no se recoja: avisa cuando el usuario cambia el acento o el modo claro/oscuro de Windows.
    private readonly UISettings _coloresDeWindows = new();
    private PapelMicaBackdrop? _papelMica;
    private bool _comoWindows = true;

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
            Raiz.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }

        PonerElMaterial();
        Raiz.ActualThemeChanged += (_, _) => AlCambiarElTema();
        AlCambiarElTema();

        // En Como Windows, el acento sigue al de Windows sin reiniciar. El aviso llega fuera del hilo de interfaz.
        _coloresDeWindows.ColorValuesChanged += (_, _) => DispatcherQueue.TryEnqueue(() =>
        {
            if (_comoWindows)
            {
                PaletaDelTema.RenovarFluent();
                Refrescar(Raiz.RequestedTheme);
            }
        });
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

    /// <summary>
    /// Aplica el tema de FIRMATH: sus colores, su material y su modo (Como Windows sigue el claro u oscuro de Windows).
    /// </summary>
    internal void AplicarTema(Tema tema)
    {
        _comoWindows = tema == Tema.ComoWindows;
        PaletaDelTema.Aplicar(_comoWindows);
        PonerElMaterial();
        Refrescar(tema switch
        {
            Tema.Claro => ElementTheme.Light,
            Tema.Oscuro => ElementTheme.Dark,
            _ => ElementTheme.Default,
        });
        AlCambiarElTema();
    }

    /// <summary>
    /// Pone el modo y hace que todo el contenido vuelva a resolver sus ThemeResource con los diccionarios y el acento actuales:
    /// solo lo hace al cambiar su tema efectivo, así que pasa un instante por el contrario (en el mismo fotograma, sin verse).
    /// </summary>
    private void Refrescar(ElementTheme modo)
    {
        Raiz.RequestedTheme = Raiz.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        Raiz.RequestedTheme = modo;
    }

    /// <summary>Mica base sin tinte en Como Windows (nunca Mica Alt) y Mica teñido con papel en Papel y Papel nocturno.</summary>
    private void PonerElMaterial()
    {
        if (!PapelMicaBackdrop.Disponible)
        {
            return;
        }

        if (_comoWindows)
        {
            if (SystemBackdrop is not MicaBackdrop)
            {
                SystemBackdrop = new MicaBackdrop { Kind = MicaKind.Base };
            }
        }
        else
        {
            _papelMica ??= new PapelMicaBackdrop();
            if (!ReferenceEquals(SystemBackdrop, _papelMica))
            {
                SystemBackdrop = _papelMica;
            }
        }
    }

    private void AlCambiarElTema()
    {
        var oscuro = Raiz.ActualTheme == ElementTheme.Dark;
        if (!_comoWindows)
        {
            _papelMica?.AplicarTema(oscuro);
        }

        AppWindow.TitleBar.PreferredTheme = Raiz.RequestedTheme switch
        {
            ElementTheme.Light => TitleBarTheme.Light,
            ElementTheme.Dark => TitleBarTheme.Dark,
            _ => TitleBarTheme.UseDefaultAppMode,
        };
    }
}
