using System.Numerics;

using Firmath.Presentation.Inicio;

using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

using Windows.UI;

namespace Firmath.App.WinUI;

/// <summary>
/// El splash como capa de la ventana principal: el símbolo y la palabra FIRMATH en el centro y, abajo, «Desarrollado por
/// ATHENDAT» teñido con el color de texto del tema efectivo (oscuro en tema claro y claro en tema oscuro). Los tiempos
/// (mínimo, indicador y límite) los decide <see cref="SplashDeArranque"/>; aquí solo se pinta.
/// </summary>
public sealed partial class CapaDelSplash : UserControl
{
    private const string Mascara = "ms-appx:///Assets/DesarrolladoPorAthendat.png";
    private const int MsDeEntrada = 250;

    private CompositionColorBrush? _tinte;
    private LoadedImageSurface? _superficie;

    public CapaDelSplash()
    {
        InitializeComponent();
        AutomationProperties.SetName(this, SplashDeArranque.TextoIniciando);
        AutomationProperties.SetName(Credito, SplashDeArranque.TextoDesarrolladoPor);
        BotonCerrar.Content = SplashDeArranque.TextoCerrar;
        Loaded += (_, _) => PintarElCredito();
        ActualThemeChanged += (_, _) => ActualizarElTinte();
        Unloaded += (_, _) => _superficie?.Dispose();
    }

    /// <summary>Se pulsa «Cerrar FIRMATH» en el error.</summary>
    public event EventHandler? CerrarPedido;

    /// <summary>
    /// Termina cuando la capa ya está en pantalla (cargada y con dos fotogramas compuestos), para mostrar la ventana sin
    /// fotograma negro. Nunca se queda esperando: como mucho, <paramref name="limite"/>.
    /// </summary>
    public Task PintadaAsync(TimeSpan limite)
    {
        var pintada = new TaskCompletionSource();
        var fotogramas = 0;

        void AlComponer(object? sender, object e)
        {
            if (IsLoaded && ++fotogramas >= 2)
            {
                CompositionTarget.Rendering -= AlComponer;
                pintada.TrySetResult();
            }
        }

        CompositionTarget.Rendering += AlComponer;
        return EsperarAsync();

        async Task EsperarAsync()
        {
            await ComoMucho(pintada.Task, limite).ConfigureAwait(true);
            CompositionTarget.Rendering -= AlComponer;
        }
    }

    /// <summary>Prepara la entrada: el contenido empieza invisible si se va a animar.</summary>
    public void PrepararEntrada(bool animar) => Contenido.Opacity = animar ? 0 : 1;

    /// <summary>El contenido entra con un fundido (o aparece sin animar).</summary>
    public Task EntrarAsync(bool animar) => Fundir(Contenido, 1, animar, MsDeEntrada);

    /// <summary>Muestra el indicador de progreso pequeño (la inicialización pasa de 3 s).</summary>
    public void MostrarIndicador()
    {
        Indicador.Visibility = Visibility.Visible;
        Indicador.IsActive = true;
    }

    /// <summary>Muestra el error en la propia capa, con el botón para cerrar la app. Nunca en una ventana emergente.</summary>
    public void MostrarError(string mensaje)
    {
        Indicador.IsActive = false;
        Indicador.Visibility = Visibility.Collapsed;
        Contenido.Opacity = 1;
        Error.Message = mensaje;
        Error.IsOpen = true;
    }

    /// <summary>Lleva la opacidad de <paramref name="elemento"/> a <paramref name="hasta"/>, con fundido o sin él.</summary>
    internal static Task Fundir(UIElement elemento, double hasta, bool animar, int milisegundos)
    {
        if (!animar)
        {
            elemento.Opacity = hasta;
            return Task.CompletedTask;
        }

        var animacion = new DoubleAnimation
        {
            To = hasta,
            Duration = TimeSpan.FromMilliseconds(milisegundos),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(animacion, elemento);
        Storyboard.SetTargetProperty(animacion, nameof(UIElement.Opacity));
        var guion = new Storyboard();
        guion.Children.Add(animacion);

        var fin = new TaskCompletionSource();
        guion.Completed += (_, _) =>
        {
            elemento.Opacity = hasta;
            fin.TrySetResult();
        };
        guion.Begin();

        // Si el guion no llegara a completarse (la ventana se cierra a medias), no se queda nadie esperando.
        return ComoMucho(fin.Task, TimeSpan.FromMilliseconds(milisegundos + 500));
    }

    /// <summary>Espera a <paramref name="tarea"/>, pero nunca más de <paramref name="limite"/>.</summary>
    private static async Task ComoMucho(Task tarea, TimeSpan limite)
    {
        try
        {
            await tarea.WaitAsync(limite).ConfigureAwait(true);
        }
        catch (TimeoutException)
        {
        }
    }

    private void AlCerrar(object sender, RoutedEventArgs e) => CerrarPedido?.Invoke(this, EventArgs.Empty);

    /// <summary>El crédito: un color del tema enmascarado con el PNG blanco sobre transparente.</summary>
    private void PintarElCredito()
    {
        if (_tinte is not null)
        {
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(Credito).Compositor;
        _superficie = LoadedImageSurface.StartLoadFromUri(new Uri(Mascara));
        var mascara = compositor.CreateSurfaceBrush(_superficie);
        mascara.Stretch = CompositionStretch.Uniform;

        _tinte = compositor.CreateColorBrush(ColorDelTexto());
        var pincel = compositor.CreateMaskBrush();
        pincel.Source = _tinte;
        pincel.Mask = mascara;

        var sprite = compositor.CreateSpriteVisual();
        sprite.Brush = pincel;
        sprite.RelativeSizeAdjustment = Vector2.One;
        ElementCompositionPreview.SetElementChildVisual(Credito, sprite);
    }

    private void ActualizarElTinte()
    {
        if (_tinte is not null)
        {
            _tinte.Color = ColorDelTexto();
        }
    }

    /// <summary>El color de texto secundario del tema efectivo de la capa.</summary>
    private Color ColorDelTexto()
    {
        var clave = ActualTheme == ElementTheme.Dark ? "Dark" : "Light";
        var recursos = Application.Current.Resources;
        if (recursos.ThemeDictionaries.TryGetValue(clave, out var tema)
            && tema is ResourceDictionary diccionario
            && diccionario.TryGetValue("TextFillColorSecondaryBrush", out var pincel)
            && pincel is SolidColorBrush solido)
        {
            return solido.Color;
        }

        return recursos.TryGetValue("TextFillColorSecondaryBrush", out var general) && general is SolidColorBrush s
            ? s.Color
            : ActualTheme == ElementTheme.Dark ? Microsoft.UI.Colors.White : Microsoft.UI.Colors.Black;
    }
}
