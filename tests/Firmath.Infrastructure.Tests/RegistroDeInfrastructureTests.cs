// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Infrastructure.Tests;

public sealed class RegistroDeInfrastructureTests
{
    [Fact]
    public void El_registro_de_Infrastructure_se_puede_encadenar_y_construir()
    {
        var servicios = new ServiceCollection();

        var devuelto = servicios.AddFirmathInfrastructure();

        Assert.Same(servicios, devuelto);
        using var proveedor = devuelto.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    [Fact]
    public void Registra_el_cliente_RFC_3161_como_servicio_de_sellado()
    {
        using var proveedor = new ServiceCollection().AddFirmathInfrastructure().BuildServiceProvider();

        Assert.IsType<SelloDeTiempo.ClienteRfc3161>(proveedor.GetRequiredService<Core.Firma.ITimestampClient>());
    }

    [Fact]
    public void Registra_la_revocacion_en_linea_por_OCSP_y_CRL()
    {
        using var proveedor = new ServiceCollection().AddFirmathInfrastructure().BuildServiceProvider();

        Assert.IsType<Revocacion.RevocacionEnLinea>(proveedor.GetRequiredService<Core.Verificacion.IRevocationChecker>());
    }
}
