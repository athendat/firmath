using Firmath.Core.Verificacion;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Infrastructure.Tests;

/// <summary>
/// Los certificados de confianza incrustados desde <c>src/Firmath.Infrastructure/Anclas/</c> (solo certificados públicos de
/// las autoridades; las huellas son las del README de esa carpeta).
/// </summary>
public sealed class AnclasIncluidasTests
{
    [Fact]
    public void La_unica_ancla_es_la_raiz_nacional_y_las_AC_de_XETID_son_intermedios()
    {
        using var proveedor = new ServiceCollection().AddFirmathInfrastructure().BuildServiceProvider();

        var anclas = proveedor.GetRequiredService<AnclasDeConfianza>();

        Assert.Equal(["67F8589BBB97E438CD307902CB38011246627013"], anclas.Anclas.Select(c => c.Thumbprint));
        Assert.Equal(
            ["9004A3F55C0BC544149BC845EC36053E67C05797", "F739F142839F3DB60406FC1D1971B654DEDDB50A"],
            anclas.Intermedios.Select(c => c.Thumbprint).Order());
    }

    [Fact]
    public void Mientras_no_haya_revocacion_real_la_consulta_devuelve_no_comprobado()
    {
        using var proveedor = new ServiceCollection().AddFirmathInfrastructure().BuildServiceProvider();
        var anclas = proveedor.GetRequiredService<AnclasDeConfianza>();

        var estado = proveedor.GetRequiredService<IRevocationChecker>().Consultar(anclas.Intermedios[0], [.. anclas.Intermedios, .. anclas.Anclas], DateTimeOffset.UtcNow, permitida: false);

        Assert.Equal(EstadoDeRevocacion.NoComprobado, estado);
    }
}
