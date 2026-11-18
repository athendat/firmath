using Firmath.App.Maui.Servicios;
using Firmath.App.Maui.Vistas;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Temas;

using Microsoft.Extensions.Logging;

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

        builder.Services.AddFirmath<MiPdfEngine>();

        builder.Services.AddSingleton<Movimiento>();
        builder.Services.AddSingleton<INavigationService, NavegacionConShell>();
        builder.Services.AddSingleton<IThemeService, ServicioDeTema>();
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<MesaPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
