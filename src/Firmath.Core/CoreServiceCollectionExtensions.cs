// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Core;

/// <summary>Registro en DI de Core y del motor PDF.</summary>
public static class CoreServiceCollectionExtensions
{
    /// <summary>Registra los casos de uso de Core.</summary>
    public static IServiceCollection AddFirmathCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTransient<ImportarCertificado>();
        services.AddTransient<CrearApariencia>();
        // Singleton: la tarjeta de la barra y Mis certificados comparten el aviso de cambios.
        services.AddSingleton<GestionarCertificados>();
        services.AddTransient<ColocarFirma>();
        services.AddTransient<FirmarDocumento>();
        services.AddTransient<VerificarDocumento>();
        services.AddTransient<AbrirPdf>();
        return services;
    }

    /// <summary>
    /// Elige al compilar el motor PDF que implementa <see cref="IPdfEngine"/> (ADR 0003).
    /// No hay interruptor en ejecución.
    /// </summary>
    public static IServiceCollection AddFirmathPdf<TMotor>(this IServiceCollection services)
        where TMotor : class, IPdfEngine
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IPdfEngine, TMotor>();
        return services;
    }
}
