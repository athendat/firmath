using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Anclas;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Infrastructure.Revocacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Firmath.Infrastructure;

/// <summary>Registro en DI de lo que no depende del motor PDF: CMS, PKCS#12, OCSP/CRL y TSA.</summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Registra los adaptadores de Infrastructure.</summary>
    public static IServiceCollection AddFirmathInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IClock, RelojDelSistema>();
        services.AddSingleton<ILectorPkcs12, LectorPkcs12>();
        services.TryAddSingleton<ICertificateStore, AlmacenDeCertificadosEnMemoria>();
        services.AddSingleton<IFirmanteCms, FirmanteCmsCades>();
        services.AddSingleton<ISignatureVerifier, VerificadorDeCms>();
        services.AddSingleton<IRevocationChecker, RevocacionNoComprobada>();
        services.AddSingleton(_ => AnclasIncluidas.Cargar());
        return services;
    }
}
