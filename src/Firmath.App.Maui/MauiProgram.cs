using Firmath.App.Maui.Servicios;
using Firmath.App.Maui.Vistas;
using Firmath.Core.Certificados;
using Firmath.Infrastructure.Certificados;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;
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
            eventos.AddAndroid(android => android
                .OnConfigurationChanged((_, _) =>
                    IPlatformApplication.Current?.Services.GetService<ServicioDeTema>()?.AlCambiarElSistema())
                // Compartir → FIRMATH: en frío llega en OnCreate; con la app abierta (SingleTask), en OnNewIntent.
                .OnCreate((actividad, _) =>
                    IPlatformApplication.Current?.Services.GetService<ArchivosRecibidos>()?.Recibir(actividad, actividad.Intent))
                .OnNewIntent((actividad, intent) =>
                    IPlatformApplication.Current?.Services.GetService<ArchivosRecibidos>()?.Recibir(actividad, intent)));
#endif
        });

        builder.Services.AddFirmath<MiPdfEngine>();

        builder.Services.AddSingleton<Movimiento>();
        builder.Services.AddSingleton<INavigationService, NavegacionConShell>();
        builder.Services.AddSingleton<ServicioDeTema>();
        builder.Services.AddSingleton<IThemeService>(s => s.GetRequiredService<ServicioDeTema>());
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<MesaPage>();
        builder.Services.AddTransient<ImportarCertificadoPage>();
        builder.Services.AddTransient<CertificadosPage>();
        builder.Services.AddTransient<ConfirmarPage>();
        builder.Services.AddTransient<FirmadoPage>();

        // Servicios de plataforma de Android.
        builder.Services.AddSingleton<Firmath.Presentation.Servicios.IDispatcher, MauiDispatcher>();
        builder.Services.AddSingleton<Firmath.Presentation.Servicios.IFilePicker, MauiFilePicker>();
        builder.Services.AddSingleton<IRutasDeUsuario, RutasEnAndroid>();
        builder.Services.AddSingleton<IGuardadoDeFirmados, GuardadoEnMediaStore>();
        builder.Services.AddSingleton<ArchivosEnAndroid>();
        builder.Services.AddSingleton<IShareService>(s => s.GetRequiredService<ArchivosEnAndroid>());
        builder.Services.AddSingleton<ILanzadorDeArchivos>(s => s.GetRequiredService<ArchivosEnAndroid>());
        builder.Services.AddSingleton<ArchivosRecibidos>();

        // Certificados recordados: AES-GCM con la clave en Android Keystore, en un archivo de AppDataDirectory.
        // La carpeta «certificados» está excluida de la copia de seguridad (reglas_de_copia.xml y extraccion_de_datos.xml).
        builder.Services.AddSingleton<ICifradorDeBytes, CifradorConKeystore>();
        builder.Services.AddSingleton<ICertificateStore>(s => new AlmacenDeCertificadosCifrado(
            Path.Combine(FileSystem.AppDataDirectory, "certificados"),
            s.GetRequiredService<ICifradorDeBytes>()));
        builder.Services.AddSingleton<ITextosDeCertificados, TextosDeCertificadosMovil>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Copias de .p12 y PDF de sesiones anteriores en la caché. Antes de crear la actividad, para no borrar
        // lo que llegue con Compartir en este arranque.
        ArchivosRecibidos.LimpiarCopias();

        return builder.Build();
    }
}
