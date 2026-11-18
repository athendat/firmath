using Firmath.Core.Pdf;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Core;

/// <summary>Registro en DI de Core y del motor PDF.</summary>
public static class CoreServiceCollectionExtensions
{
    /// <summary>Registra los casos de uso de Core.</summary>
    public static IServiceCollection AddFirmathCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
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
