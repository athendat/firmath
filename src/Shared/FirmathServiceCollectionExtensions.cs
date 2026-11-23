// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Infrastructure;
using Firmath.Infrastructure.Firma;
using Firmath.Presentation;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
    {
        services
            .AddFirmathCore()
            .AddFirmathInfrastructure()
            .AddFirmathPdf<TMotor>()
            .AddFirmathPresentation();

        // La colocación recordada en memoria por defecto; cada app registra la suya (en disco) después.
        services.TryAddSingleton<IColocacionRecordadaStore, AlmacenDeColocacionEnMemoria>();
        return services;
    }
}
