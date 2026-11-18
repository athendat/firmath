using Firmath.Core;
using Firmath.Core.Pdf;
using Firmath.Infrastructure;
using Firmath.Presentation;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath;

/// <summary>
/// Composición compartida por las apps (se enlaza como código fuente en WinUI y MAUI,
/// que son las únicas que dependen de todas las capas). Cada app añade después sus
/// servicios de plataforma.
/// </summary>
internal static class FirmathServiceCollectionExtensions
{
    /// <summary>Registra Core, Infrastructure, el motor PDF elegido y los ViewModels.</summary>
    public static IServiceCollection AddFirmath<TMotor>(this IServiceCollection services)
        where TMotor : class, IPdfEngine
        => services
            .AddFirmathCore()
            .AddFirmathInfrastructure()
            .AddFirmathPdf<TMotor>()
            .AddFirmathPresentation();
}
