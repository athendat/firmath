using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Infrastructure;

/// <summary>Registro en DI de lo que no depende del motor PDF: CMS, PKCS#12, OCSP/CRL y TSA.</summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Registra los adaptadores de Infrastructure.</summary>
    public static IServiceCollection AddFirmathInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services;
    }
}
