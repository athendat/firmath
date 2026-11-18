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
        return services;
    }
}
