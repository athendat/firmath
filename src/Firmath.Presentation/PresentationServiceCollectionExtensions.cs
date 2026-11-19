using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;

using Microsoft.Extensions.DependencyInjection;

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

        // El resto de pantallas se crean nuevas cada vez que se abren.
        services.AddTransient<ImportarCertificadoViewModel>();
        services.AddTransient<ConfirmarViewModel>();
        services.AddTransient<CertificadosViewModel>();
        services.AddTransient<FirmadoViewModel>();
        services.AddTransient<BienvenidaViewModel>();
        services.AddTransient<CrearFirmaViewModel>();

        // Qué pantalla ve el usuario al abrir la app.
        services.AddSingleton<Arranque>();
        services.AddTransient<Verificar.VerificarViewModel>();
        return services;
    }
}
