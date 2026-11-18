using Firmath.App.Maui.Servicios;
using Firmath.App.Maui.Vistas;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Temas;

using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;

namespace Firmath.App.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fuentes =>
            {
                // Fraunces para títulos y la palabra FIRMATH; las manuscritas para el nombre escrito.
                // La interfaz usa la fuente del sistema.
                fuentes.AddFont("Fraunces-Medium.ttf", "FrauncesMedium");
                fuentes.AddFont("Fraunces-SemiBold.ttf", "FrauncesSemiBold");
                fuentes.AddFont("Caveat-Regular.ttf", "Caveat");
                fuentes.AddFont("NothingYouCouldDo.ttf", "NothingYouCouldDo");
                fuentes.AddFont("ReenieBeanie.ttf", "ReenieBeanie");
            });

        builder.ConfigureLifecycleEvents(eventos =>
        {
#if ANDROID
            // Modo noche cambiado con la app abierta: RequestedThemeChanged no siempre llega.
            eventos.AddAndroid(android => android.OnConfigurationChanged((_, _) =>
                IPlatformApplication.Current?.Services.GetService<ServicioDeTema>()?.AlCambiarElSistema()));
#endif
        });

        builder.Services.AddFirmath<MiPdfEngine>();

        builder.Services.AddSingleton<Movimiento>();
        builder.Services.AddSingleton<INavigationService, NavegacionConShell>();
        builder.Services.AddSingleton<ServicioDeTema>();
        builder.Services.AddSingleton<IThemeService>(s => s.GetRequiredService<ServicioDeTema>());
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<MesaPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
