using System.Numerics;
using System.Runtime.InteropServices;

using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;

using Windows.UI.ViewManagement;

namespace Firmath.App.WinUI;

/// <summary>
/// La pantalla de bienvenida (splash): ventana propia sin bordes ni barra de título, centrada, con acrílico de fondo
/// (respaldo sólido si el sistema no lo admite), el logo, la versión y una barra de progreso indeterminada.
/// Entra con un fundido y un ligero zoom, y sale con un fundido; con «Efectos de animación» desactivado en Windows
/// aparece y desaparece sin animar.
/// </summary>
/// <remarks>
/// Acrílico y no Mica: Mica es el material de las ventanas duraderas con barra de título, tomado del fondo de
/// pantalla y casi sin contraste en una ventana pequeña; el acrílico es el de las superficies pequeñas y
/// transitorias, y deja ver lo que hay detrás.
/// </remarks>
public sealed partial class PantallaDeBienvenida : Window
{
    private const int AnchoEnEpx = 520;
    private const int AltoEnEpx = 320;
    private const int MsDeEntrada = 260;
    private const int MsDeSalida = 200;

    // Esquinas redondeadas de Windows 11 (DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND).
    private const uint AtributoDeEsquinas = 33;
    private const int EsquinasRedondeadas = 2;

    private readonly bool _animar = new UISettings().AnimationsEnabled;

    public PantallaDeBienvenida()
    {
        InitializeComponent();

        if (DesktopAcrylicController.IsSupported())
        {
            SystemBackdrop = new Microsoft.UI.Xaml.Media.DesktopAcrylicBackdrop();
        }
        else
        {
            // Sin material (Windows 10 antiguo o sin efectos de transparencia): color sólido del tema.
            Raiz.Background = (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"];
        }

        Version.Text = VersionDelPaquete();

        var presentador = OverlappedPresenter.Create();
        presentador.SetBorderAndTitleBar(false, false);
        presentador.IsResizable = false;
        presentador.IsMaximizable = false;
        presentador.IsMinimizable = false;
        AppWindow.SetPresenter(presentador);
        AppWindow.IsShownInSwitchers = false;
        AppWindow.SetIcon("Assets/AppIcon.ico");

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var escala = GetDpiForWindow(hwnd) / 96.0;
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var ancho = (int)Math.Round(AnchoEnEpx * escala);
        var alto = (int)Math.Round(AltoEnEpx * escala);
        AppWindow.MoveAndResize(new global::Windows.Graphics.RectInt32(
            area.X + ((area.Width - ancho) / 2),
            area.Y + ((area.Height - alto) / 2),
            ancho,
            alto));

        var esquinas = EsquinasRedondeadas;
        _ = DwmSetWindowAttribute(hwnd, AtributoDeEsquinas, ref esquinas, sizeof(int));

        if (_animar)
        {
            ElementCompositionPreview.GetElementVisual(Contenido).Opacity = 0f;
        }
    }

    /// <summary>Muestra la ventana y anima la entrada.</summary>
    public async Task MostrarAsync()
    {
        Activate();
        if (!_animar)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(Contenido);
        var compositor = visual.Compositor;
        visual.CenterPoint = new Vector3(AnchoEnEpx / 2f, AltoEnEpx / 2f, 0);
        visual.Scale = new Vector3(0.96f, 0.96f, 1f);
        var suave = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
        var duracion = TimeSpan.FromMilliseconds(MsDeEntrada);

        var opacidad = compositor.CreateScalarKeyFrameAnimation();
        opacidad.InsertKeyFrame(1f, 1f, suave);
        opacidad.Duration = duracion;
        var escala = compositor.CreateVector3KeyFrameAnimation();
        escala.InsertKeyFrame(1f, Vector3.One, suave);
        escala.Duration = duracion;
        visual.StartAnimation("Opacity", opacidad);
        visual.StartAnimation("Scale", escala);
        await Task.Delay(duracion).ConfigureAwait(true);
    }

    /// <summary>Funde el contenido y cierra la ventana.</summary>
    public async Task OcultarAsync()
    {
        if (_animar)
        {
            var visual = ElementCompositionPreview.GetElementVisual(Contenido);
            var animacion = visual.Compositor.CreateScalarKeyFrameAnimation();
            animacion.InsertKeyFrame(1f, 0f);
            animacion.Duration = TimeSpan.FromMilliseconds(MsDeSalida);
            visual.StartAnimation("Opacity", animacion);
            await Task.Delay(animacion.Duration).ConfigureAwait(true);
        }

        Close();
    }

    /// <summary>
    /// Muestra el fallo de arranque en la propia bienvenida (nunca en una ventana emergente) y espera a que el usuario
    /// la cierre.
    /// </summary>
    public Task MostrarErrorAsync(string mensaje)
    {
        Progreso.Visibility = Visibility.Collapsed;
        Estado.Text = "FIRMATH no pudo iniciarse. " + mensaje;
        Estado.Foreground = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"];
        Cerrar.Visibility = Visibility.Visible;
        var cierre = new TaskCompletionSource();
        Closed += (_, _) => cierre.TrySetResult();
        Activate();
        return cierre.Task;
    }


    private void AlCerrar(object sender, RoutedEventArgs e) => Close();

    private static string VersionDelPaquete()
    {
        try
        {
            var v = global::Windows.ApplicationModel.Package.Current.Id.Version;
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }
        catch (InvalidOperationException)
        {
            // Sin identidad de paquete (ejecutada suelta): la versión del ensamblado.
            var v = typeof(PantallaDeBienvenida).Assembly.GetName().Version;
            return v is null ? string.Empty : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(nint hwnd, uint atributo, ref int valor, int tamano);
}
