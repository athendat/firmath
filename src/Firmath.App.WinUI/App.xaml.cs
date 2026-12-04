// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Runtime.InteropServices;

using Firmath.App.WinUI.Servicios;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Infrastructure.Ajustes;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.IText;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;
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
        builder.Services.AddSingleton<IFilePicker, WinUiFilePicker>();
        builder.Services.AddSingleton<IDispatcher>(_ => new WinUiDispatcher(DispatcherQueue));
        builder.Services.AddSingleton<ILanzadorDeArchivos, LanzadorDeArchivos>();
        builder.Services.AddSingleton<IAbridorDeEnlaces, AbridorDeEnlaces>();
        builder.Services.AddSingleton<IRutasDeUsuario, RutasDeUsuario>();
        builder.Services.AddSingleton<IVersionDelProducto, VersionDelPaquete>();
        builder.Services.AddSingleton<ISelectorDeImagenes, WinUiSelectorDeImagenes>();
        builder.Services.AddSingleton<IAppearanceRenderer, RenderizadorDeApariencia>();
        builder.Services.AddSingleton<IServicioDeTema>(_ => new ServicioDeTemaEnLaVentana(() => (MainWindow)Window));

        // «Firmar con FIRMATH» en el Explorador: la activación ya se leyó en Program.Main.
        builder.Services.AddSingleton<IShellIntegration>(Program.Explorador);

        // Las páginas del PDF con Windows.Data.Pdf: con él, abrir un PDF pasa por Colocar.
        builder.Services.AddSingleton<IPdfPageRenderer, RenderizadorDePaginasWindows>();
        builder.Services.AddSingleton<IAparienciaStore>(_ => new AparienciaEnArchivo(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FIRMATH", "apariencia.json")));
        builder.Services.AddSingleton<ISettingsStore>(_ => new ArchivoDeAjustes(Path.Combine(RutasDeUsuario.CarpetaDeDatos, "ajustes.json")));
        builder.Services.AddSingleton<IAceptacionStore>(_ => new ArchivoDeAceptacion(Path.Combine(RutasDeUsuario.CarpetaDeDatos, "aceptacion.json")));
        builder.Services.AddSingleton<IColocacionRecordadaStore>(_ => new ArchivoDeColocacionRecordada(Path.Combine(RutasDeUsuario.CarpetaDeDatos, "colocacion.json")));
        builder.Services.AddSingleton<IRecentDocumentsStore>(_ => new ArchivoDeRecientes(Path.Combine(global::Windows.Storage.ApplicationData.Current.LocalFolder.Path, "recientes.json")));

        // Los certificados recordados, cifrados con DPAPI de la cuenta (reemplaza al almacén en memoria).
        builder.Services.AddSingleton<ICertificateStore>(_ => new AlmacenDeCertificadosDpapi(Path.Combine(CarpetaDeDatos.Ruta, "certificados")));
        _host = builder.Build();
    }

    /// <summary>Lo más que se espera a que el splash esté pintado antes de mostrar la ventana.</summary>
    private static readonly TimeSpan EsperaDelPrimerFotograma = TimeSpan.FromSeconds(1);

    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        var animar = !_host.Services.GetRequiredService<Movimiento>().Reducido;

        // La ventana principal, con el splash como capa. Se oculta (cloak de DWM) hasta que la capa está pintada: así
        // colocarla, maximizarla y aplicar el tema no dejan ver ningún fotograma negro ni un tamaño intermedio.
        var ventana = _host.Services.GetRequiredService<MainWindow>();
        Window = ventana;
        var splash = ventana.CapaDelSplash;
        splash.CerrarPedido += (_, _) => Cerrar();
        Window.Closed += (_, _) =>
        {
            _host.StopAsync().GetAwaiter().GetResult();
            _host.Dispose();
        };
        Ocultar(WindowHandle, true);

        // El tema y el estado de la ventana se aplican antes de mostrarla. Si fallan, la ventana abre igual (maximizada,
        // con el tema de Windows) y el fallo se ve en el splash.
        string? errorPrevio = null;
        try
        {
            AplicarAjustesDeLaVentana();
        }
#pragma warning disable CA1031 // Cualquier fallo de arranque se muestra en el splash; nunca en una ventana emergente.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            errorPrevio = SplashDeArranque.ErrorAlIniciar(ex);
        }

        splash.PrepararEntrada(animar);
        Window.Activate();
        await splash.PintadaAsync(EsperaDelPrimerFotograma).ConfigureAwait(true);
        Ocultar(WindowHandle, false);
        await splash.EntrarAsync(animar).ConfigureAwait(true);

        var resultado = errorPrevio is not null
            ? new ResultadoDelSplash(errorPrevio)
            : await new SplashDeArranque(espera => Task.Delay(espera))
                .EjecutarAsync(InicializarAsync, splash.MostrarIndicador).ConfigureAwait(true);

        if (resultado.Error is { } error)
        {
            // El error se lee en el propio splash, con un botón para cerrar la app.
            splash.MostrarError(error);
            return;
        }

        await ventana.OcultarSplashAsync(animar).ConfigureAwait(true);
    }

    /// <summary>
    /// La inicialización que cubre el splash: los servicios se arrancan fuera del hilo de interfaz; las pantallas, en él. Muestra
    /// la Mesa (con el certificado predeterminado, si hay recordados); encima, «Antes de empezar» si faltan por aceptar los
    /// textos legales, y si no, la Bienvenida la primera vez o Importar si falta
    /// el certificado. Después, el archivo de «Firmar con FIRMATH», si la app se abrió con uno.
    /// </summary>
    private async Task InicializarAsync()
    {
        await Task.Run(_host.Start).ConfigureAwait(true);
        await _host.Services.GetRequiredService<Arranque>().IniciarAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// El tema que el usuario guardó en Ajustes (Sistema si nunca lo cambió) y el estado de la ventana: abre como el
    /// usuario la dejó (maximizada la primera vez) y lo recuerda al cerrar. El tema va antes de mostrar la ventana.
    /// </summary>
    private void AplicarAjustesDeLaVentana()
    {
        var carpetaPorDefecto = _host.Services.GetRequiredService<IRutasDeUsuario>().CarpetaDeFirmados;
        var almacen = _host.Services.GetRequiredService<ISettingsStore>();
        var ajustes = almacen.CargarOPredeterminados(carpetaPorDefecto);

        _host.Services.GetRequiredService<IServicioDeTema>().Aplicar(ajustes.Tema);
        EstadoDeLaVentana.Aplicar(Window.AppWindow, ajustes.Ventana);
        Window.AppWindow.Closing += (_, _) =>
            EstadoDeLaVentana.Guardar(almacen, carpetaPorDefecto, EstadoDeLaVentana.Leer(Window.AppWindow));
    }

    /// <summary>«Cerrar FIRMATH» en el error del splash.</summary>
    private void Cerrar()
    {
        Window.Close();
        Exit();
    }

    /// <summary>Oculta o muestra la ventana con el cloak de DWM: sigue componiéndose, pero no se ve.</summary>
    private static void Ocultar(nint hwnd, bool oculta)
    {
        var valor = oculta ? 1 : 0;
        _ = DwmSetWindowAttribute(hwnd, AtributoDeCloak, ref valor, sizeof(int));
    }

    // DWMWA_CLOAK.
    private const uint AtributoDeCloak = 13;

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(nint hwnd, uint atributo, ref int valor, int tamano);
}
