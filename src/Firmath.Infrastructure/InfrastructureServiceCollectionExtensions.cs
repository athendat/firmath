// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Anclas;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Infrastructure.Revocacion;
using Firmath.Infrastructure.SelloDeTiempo;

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
        services.AddSingleton<IRevocationChecker>(_ => new RevocacionEnLinea(ClienteHttp(TimeSpan.FromSeconds(10))));
        services.AddSingleton<ITimestampClient>(_ => new ClienteRfc3161(ClienteHttp(TimeSpan.FromSeconds(15))));
        services.AddSingleton(_ => AnclasIncluidas.Cargar());
        return services;
    }

    /// <summary>
    /// Un <see cref="HttpClient"/> propio para cada servicio en línea, con tiempo de espera corto y respuestas pequeñas
    /// (un token o una respuesta OCSP ocupan pocos KB; una CRL, algo más).
    /// </summary>
    private static HttpClient ClienteHttp(TimeSpan espera) => new() { Timeout = espera, MaxResponseContentBufferSize = 8 * 1024 * 1024 };
}
