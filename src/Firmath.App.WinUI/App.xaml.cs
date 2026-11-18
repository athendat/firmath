using Firmath.App.WinUI.Servicios;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Temas;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;

namespace Firmath.App.WinUI;

/// <summary>
/// Punto de entrada de la app. Construye el host genérico con la composición
/// compartida de FIRMATH y los servicios propios de Windows.
/// </summary>
public partial class App : Application
{
    private readonly IHost _host;

    /// <summary>La ventana principal.</summary>
    public static Window Window { get; private set; } = null!;

    /// <summary>El dispatcher del hilo de interfaz.</summary>
    public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;

    /// <summary>El HWND de la ventana principal, para la interoperabilidad con WinRT.</summary>
    public static nint WindowHandle =>
        WinRT.Interop.WindowNative.GetWindowHandle(Window);

    /// <summary>Los servicios de la app.</summary>
    public static IServiceProvider Services => ((App)Current)._host.Services;

    public App()
    {
        InitializeComponent();

        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddFirmath<MiPdfEngine>();
        builder.Services.AddSingleton<MainWindow>();
        builder.Services.AddSingleton<Movimiento>();
        builder.Services.AddSingleton<INavigationService, NavegacionConFrame>();
        builder.Services.AddSingleton<IThemeService, ServicioDeTema>();
        _host = builder.Build();
    }

    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        _host.Start();
        DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        Window = _host.Services.GetRequiredService<MainWindow>();
        Window.Closed += (_, _) =>
        {
            _host.StopAsync().GetAwaiter().GetResult();
            _host.Dispose();
        };
        Window.Activate();

        // Del sistema hasta que los Ajustes guarden el tema elegido.
        _host.Services.GetRequiredService<IThemeService>().Aplicar(Tema.DelSistema);
        await _host.Services.GetRequiredService<INavigationService>().IniciarAsync().ConfigureAwait(true);
    }
}
