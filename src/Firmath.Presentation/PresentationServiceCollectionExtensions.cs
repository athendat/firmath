// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Firmath.Presentation;

/// <summary>Registro en DI de los ViewModels compartidos por las apps.</summary>
public static class PresentationServiceCollectionExtensions
{
    /// <summary>Registra los ViewModels de Presentation.</summary>
    public static IServiceCollection AddFirmathPresentation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // La Mesa vive mientras dure la app: es la raíz de la pila de navegación.
        services.AddSingleton<MesaViewModel>();

        // El certificado elegido, solo en memoria y mientras dure la app.
        services.AddSingleton<CertificadoEnSesion>();

        // La tarjeta del certificado predeterminado (barra lateral de Windows): escucha los cambios de certificados desde que arranca.
        services.TryAddSingleton<Func<INavigationService>>(sp => () => sp.GetRequiredService<INavigationService>());
        services.AddSingleton<Certificados.TarjetaDelCertificado>();

        // Textos de «Recordar» y Mis certificados: los de escritorio; Android registra los del teléfono.
        services.TryAddSingleton<ITextosDeCertificados, TextosDeCertificadosDeEscritorio>();

        // Los textos que cambian según la plataforma: los de escritorio; Android registra los del teléfono.
        services.TryAddSingleton<ITextosDeBienvenida, TextosDeBienvenidaDeEscritorio>();
        services.TryAddSingleton<ITextosDeCrearFirma, TextosDeCrearFirmaDeEscritorio>();
        services.TryAddSingleton<Ajustes.ITextosDeAjustes, Ajustes.TextosDeAjustesDeEscritorio>();
        services.TryAddSingleton<Colocar.ITextosDeColocar, Colocar.TextosDeColocarDeEscritorio>();

        // Los recientes en memoria por defecto; cada plataforma registra el suyo después (como con ICertificateStore).
        services.TryAddSingleton<IRecentDocumentsStore, AlmacenDeRecientesEnMemoria>();
        // Por defecto el firmado se queda en la carpeta elegida; Android registra el suyo (MediaStore).
        services.TryAddSingleton<IGuardadoDeFirmados, GuardadoEnLaCarpeta>();

        // El resto de pantallas se crean nuevas cada vez que se abren.
        services.AddTransient<ImportarCertificadoViewModel>();
        services.AddTransient<ConfirmarViewModel>();

        // Colocar, solo donde la plataforma registra un visor de páginas; sin él se va directo a Confirmar.
        services.TryAddSingleton<IPdfPageRenderer, SinPaginas>();
        services.AddSingleton<Colocar.ContinuarConElPdf>();
        services.AddTransient<Colocar.ColocarViewModel>();
        services.AddTransient<CertificadosViewModel>();
        services.AddTransient<FirmadoViewModel>();
        services.AddTransient<BienvenidaViewModel>();
        services.AddTransient<CrearFirmaViewModel>();
        // Recortar (#105): la pantalla (CropImageViewModel) la registra solo la plataforma que recorta (Android), junto con
        // su IImageCropper; sin él, ImageCropRequest deja pasar la imagen tal cual.
        services.AddSingleton<CrearFirma.ImageCropRequest>();

        // Qué pantalla ve el usuario al abrir la app: antes de todo, la aceptación de los textos legales. La aceptación
        // en memoria por defecto; cada plataforma registra la suya en un archivo.
        services.TryAddSingleton<Legal.IAceptacionStore, Legal.AlmacenDeAceptacionEnMemoria>();
        services.AddSingleton<Legal.ControlDeAceptacion>();
        services.AddTransient<Legal.AceptacionViewModel>();
        services.AddSingleton<PrimeraPantalla>();
        services.AddSingleton<Arranque>();

        // Los archivos que llegan del shell («Firmar con FIRMATH» en Windows). Sin menú del Explorador, no llega ninguno.
        services.TryAddSingleton<IShellIntegration, SinIntegracionConElShell>();
        services.AddSingleton<AbrirParaFirmar>();

        // La entrada única de los archivos recibidos (Android y Windows): pasa antes por las comprobaciones del arranque.
        services.AddSingleton<RecibirArchivo>();
        // La foto de «Fotografiar mi firma» que llega tras reiniciar Android la app (#104).
        services.AddSingleton<CrearFirma.RecoveredPhotoOpener>();
        services.TryAddSingleton<Ajustes.ISettingsStore, Ajustes.AlmacenDeAjustesEnMemoria>();
        // El reciente es una ruta; Android la sustituye por una que lee MediaStore.
        services.TryAddSingleton<IResolutorDeDocumentos, ResolutorDeRutaLocal>();
        services.AddTransient<Ajustes.AjustesViewModel>();
        services.AddTransient<Verificar.VerificarViewModel>();
        return services;
    }
}
