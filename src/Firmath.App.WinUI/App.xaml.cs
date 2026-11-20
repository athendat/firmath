using Firmath.App.WinUI.Servicios;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Infrastructure.Ajustes;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.IText;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Temas;
using Firmath.Windows.Common;
using Firmath.Windows.Common.Certificados;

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
        builder.Services.AddFirmath<ITextPdfEngine>();
        builder.Services.AddSingleton<MainWindow>();
        builder.Services.AddSingleton<Movimiento>();
        builder.Services.AddSingleton<INavigationService, NavegacionConFrame>();
        builder.Services.AddSingleton<IThemeService, ServicioDeTema>();
        builder.Services.AddSingleton<IFilePicker, WinUiFilePicker>();
        builder.Services.AddSingleton<IDispatcher>(_ => new WinUiDispatcher(DispatcherQueue));
        builder.Services.AddSingleton<ILanzadorDeArchivos, LanzadorDeArchivos>();
        builder.Services.AddSingleton<IRutasDeUsuario, RutasDeUsuario>();
        builder.Services.AddSingleton<ISelectorDeImagenes, WinUiSelectorDeImagenes>();
        builder.Services.AddSingleton<IAppearanceRenderer, RenderizadorDeApariencia>();

        // «Firmar con FIRMATH» en el Explorador: la activación ya se leyó en Program.Main.
        builder.Services.AddSingleton<IShellIntegration>(Program.Explorador);

        // Las páginas del PDF con Windows.Data.Pdf: con él, abrir un PDF pasa por Colocar.
        builder.Services.AddSingleton<IPdfPageRenderer, RenderizadorDePaginasWindows>();
        builder.Services.AddSingleton<IAparienciaStore>(_ => new AparienciaEnArchivo(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FIRMATH", "apariencia.json")));
        builder.Services.AddSingleton<ISettingsStore>(_ => new ArchivoDeAjustes(Path.Combine(RutasDeUsuario.CarpetaDeDatos, "ajustes.json")));
        builder.Services.AddSingleton<IColocacionRecordadaStore>(_ => new ArchivoDeColocacionRecordada(Path.Combine(RutasDeUsuario.CarpetaDeDatos, "colocacion.json")));
        builder.Services.AddSingleton<IRecentDocumentsStore>(_ => new ArchivoDeRecientes(Path.Combine(global::Windows.Storage.ApplicationData.Current.LocalFolder.Path, "recientes.json")));

        // Los certificados recordados, cifrados con DPAPI de la cuenta (reemplaza al almacén en memoria).
        builder.Services.AddSingleton<ICertificateStore>(_ => new AlmacenDeCertificadosDpapi(Path.Combine(CarpetaDeDatos.Ruta, "certificados")));
        _host = builder.Build();
    }

    /// <summary>Lo mínimo que se ve la bienvenida, para que no parpadee.</summary>
    private static readonly TimeSpan TiempoMinimoDeBienvenida = TimeSpan.FromMilliseconds(2000);

    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        var bienvenida = new PantallaDeBienvenida();
        var entrada = bienvenida.MostrarAsync();

        try
        {
            var minimo = Task.Delay(TiempoMinimoDeBienvenida);

            // Los servicios se arrancan fuera del hilo de interfaz; la ventana y las pantallas, en él.
            await Task.Run(_host.Start).ConfigureAwait(true);
            await entrada.ConfigureAwait(true);

            Window = _host.Services.GetRequiredService<MainWindow>();
            Window.Closed += (_, _) =>
            {
                _host.StopAsync().GetAwaiter().GetResult();
                _host.Dispose();
            };

            // El tema que el usuario guardó en Ajustes (Del sistema si nunca lo cambió).
            var carpetaPorDefecto = _host.Services.GetRequiredService<IRutasDeUsuario>().CarpetaDeFirmados;
            var almacen = _host.Services.GetRequiredService<ISettingsStore>();
            var ajustes = almacen.Cargar(carpetaPorDefecto);
            var tema = ajustes.Tema;

            // La ventana abre como el usuario la dejó (maximizada la primera vez) y lo recuerda al cerrar.
            EstadoDeLaVentana.Aplicar(Window.AppWindow, ajustes.Ventana);
            Window.AppWindow.Closing += (_, _) =>
                EstadoDeLaVentana.Guardar(almacen, carpetaPorDefecto, EstadoDeLaVentana.Leer(Window.AppWindow, WindowHandle));
            _host.Services.GetRequiredService<IThemeService>().Aplicar(tema);

            // La Mesa (con el certificado predeterminado, si hay recordados); encima, la Bienvenida la primera vez
            // o Importar si falta el certificado. Después, el PDF de «Firmar con FIRMATH», si la app se abrió con uno.
            await _host.Services.GetRequiredService<Arranque>().IniciarAsync().ConfigureAwait(true);
            await minimo.ConfigureAwait(true);
        }
#pragma warning disable CA1031 // Cualquier fallo de arranque se muestra al usuario; no puede quedarse detrás de la bienvenida.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            // El error se lee en la propia bienvenida, sin ventana emergente.
            await bienvenida.MostrarErrorAsync(ex.Message).ConfigureAwait(true);
            Exit();
            return;
        }

        Window.Activate();
        await bienvenida.OcultarAsync().ConfigureAwait(true);
    }
}
