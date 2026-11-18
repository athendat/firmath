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
}
