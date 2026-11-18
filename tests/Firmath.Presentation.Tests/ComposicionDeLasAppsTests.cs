using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

public sealed class ComposicionDeLasAppsTests
{
    [Fact]
    public void El_registro_de_Presentation_se_puede_encadenar()
    {
        var servicios = new ServiceCollection();

        Assert.Same(servicios, servicios.AddFirmathPresentation());
    }

    [Fact]
    public void La_composicion_compartida_de_las_apps_registra_el_motor_elegido_y_se_valida()
    {
        using var proveedor = new ServiceCollection()
            .AddFirmath<MiPdfEngine>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.IsType<MiPdfEngine>(proveedor.GetRequiredService<IPdfEngine>());
    }

    [Fact]
    public void La_composicion_compartida_resuelve_los_casos_de_uso_de_firmar()
    {
        using var proveedor = new ServiceCollection()
            .AddFirmath<MiPdfEngine>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(proveedor.GetRequiredService<ImportarCertificado>());
        Assert.NotNull(proveedor.GetRequiredService<ColocarFirma>());
        Assert.NotNull(proveedor.GetRequiredService<FirmarDocumento>());
    }
}
