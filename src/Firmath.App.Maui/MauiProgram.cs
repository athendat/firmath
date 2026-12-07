// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Servicios;
using Firmath.App.Maui.Vistas;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Infrastructure.Ajustes;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.IText;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;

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

#if ANDROID
        ContrasenaSinContenidoParaAccesibilidad.Registrar();
#endif

        builder.ConfigureLifecycleEvents(eventos =>
        {
#if ANDROID
            eventos.AddAndroid(android => android
                // El tema se aplica antes de que exista la ventana: las barras del sistema se pintan al mostrarse.
                .OnResume(_ => BarrasDelSistema.Pintar())
                // Compartir → FIRMATH: en frío llega en OnCreate; con la app abierta (SingleTask), en OnNewIntent.
                .OnCreate((actividad, _) =>
                    IPlatformApplication.Current?.Services.GetService<ArchivosRecibidos>()?.Recibir(actividad, actividad.Intent))
                .OnNewIntent((actividad, intent) =>
                    IPlatformApplication.Current?.Services.GetService<ArchivosRecibidos>()?.Recibir(actividad, intent))
                // La foto de «Fotografiar mi firma» vuelve de la app de cámara por aquí (#104).
                // Si Android reinició la app mientras la cámara estaba abierta, la foto recuperada se abre en Crear mi firma.
                .OnActivityResult((_, codigo, resultado, _) =>
                {
                    if (SystemCamera.OnActivityResult(codigo, resultado) is { } foto)
                    {
                        IPlatformApplication.Current?.Services.GetService<ArchivosRecibidos>()?.ReceivePhoto(foto);
                    }
                }));
#endif
        });

        builder.Services.AddFirmath<ITextPdfEngine>();
        builder.Services.AddSingleton<IColocacionRecordadaStore>(_ => new ArchivoDeColocacionRecordada(
            Path.Combine(FileSystem.AppDataDirectory, "colocacion.json")));

        builder.Services.AddSingleton<Movimiento>();
        builder.Services.AddSingleton<INavigationService, NavegacionConShell>();
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<MesaPage>();
        builder.Services.AddTransient<ImportarCertificadoPage>();
        builder.Services.AddTransient<CertificadosPage>();
        builder.Services.AddTransient<ConfirmarPage>();
        builder.Services.AddTransient<FirmadoPage>();
        builder.Services.AddTransient<AceptacionPage>();
        builder.Services.AddTransient<BienvenidaPage>();
        builder.Services.AddTransient<CrearFirmaPage>();
        builder.Services.AddTransient<CropImagePage>();
        builder.Services.AddTransient<ColocarPage>();
        builder.Services.AddTransient<AjustesPage>();
        builder.Services.AddTransient<VerificarPage>();

        // Servicios de plataforma de Android.
        builder.Services.AddSingleton<Firmath.Presentation.Servicios.IDispatcher, MauiDispatcher>();
        builder.Services.AddSingleton<Firmath.Presentation.Servicios.IFilePicker, MauiFilePicker>();
        builder.Services.AddSingleton<IRutasDeUsuario, RutasEnAndroid>();
        builder.Services.AddSingleton<IVersionDelProducto, VersionEnAndroid>();
        builder.Services.AddSingleton<IAbridorDeEnlaces, AbridorDeEnlaces>();
        builder.Services.AddSingleton<IServicioDeTema, ServicioDeTemaEnLaApp>();
        builder.Services.AddSingleton<IGuardadoDeFirmados, GuardadoEnMediaStore>();
        builder.Services.AddSingleton<ArchivosEnAndroid>();
        builder.Services.AddSingleton<IShareService>(s => s.GetRequiredService<ArchivosEnAndroid>());
        builder.Services.AddSingleton<ILanzadorDeArchivos>(s => s.GetRequiredService<ArchivosEnAndroid>());
        builder.Services.AddSingleton<ArchivosRecibidos>();

        // Crear mi firma y Colocar: el PNG de la apariencia, las páginas del PDF (PdfRenderer; con él, abrir un PDF
        // pasa por Colocar), la foto o la imagen de la galería y dónde se guarda la apariencia.
        builder.Services.AddSingleton<IAppearanceRenderer, RenderizadorDeAparienciaEnAndroid>();
        builder.Services.AddSingleton<IPdfPageRenderer, RenderizadorDePaginasEnAndroid>();
        builder.Services.AddSingleton<SelectorDeImagenesEnAndroid>();
        builder.Services.AddSingleton<ISelectorDeImagenes>(s => s.GetRequiredService<SelectorDeImagenesEnAndroid>());
        builder.Services.AddSingleton<ICamera, SystemCamera>();
        builder.Services.AddSingleton<IImageCropper, AndroidImageCropper>();
        builder.Services.AddTransient<CropImageViewModel>();
        builder.Services.AddSingleton<IAparienciaStore>(_ => new AparienciaEnArchivo(
            Path.Combine(FileSystem.AppDataDirectory, "apariencia.json")));
        builder.Services.AddSingleton<ITextosDeBienvenida, TextosDeBienvenidaMovil>();
        builder.Services.AddSingleton<ITextosDeCrearFirma, TextosDeCrearFirmaMovil>();
        builder.Services.AddSingleton<ITextosDeColocar, TextosDeColocarMovil>();

        // Ajustes y recientes: JSON en AppDataDirectory (sobreviven al cierre de la app). Cada reciente conserva el
        // permiso persistente de lectura sobre su URI de MediaStore. Abrir un reciente copia su URI a la caché.
        builder.Services.AddSingleton<ISettingsStore>(_ => new ArchivoDeAjustes(
            Path.Combine(FileSystem.AppDataDirectory, "ajustes.json")));
        builder.Services.AddSingleton<IAceptacionStore>(_ => new ArchivoDeAceptacion(
            Path.Combine(FileSystem.AppDataDirectory, "aceptacion.json")));
        builder.Services.AddSingleton(_ => new ArchivoDeRecientes(
            Path.Combine(FileSystem.AppDataDirectory, "recientes.json")));
        builder.Services.AddSingleton<IRecentDocumentsStore, RecientesEnAndroid>();
        builder.Services.AddSingleton<IResolutorDeDocumentos, ResolutorDeDocumentosEnAndroid>();
        builder.Services.AddSingleton<ITextosDeAjustes, TextosDeAjustesMovil>();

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
