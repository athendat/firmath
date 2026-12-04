// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Pdf.IText;
using Firmath.Presentation;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

public sealed class ComposicionDeLasAppsTests
{
    /// <summary>Lo que cada app aporta por su cuenta y los ViewModels necesitan.</summary>
    private static IServiceCollection ConServiciosDePlataforma(IServiceCollection servicios) => servicios
        .AddSingleton<Servicios.IFilePicker, Dobles.FilePickerSimulado>()
        .AddSingleton<Servicios.IDispatcher, Dobles.DispatcherSimulado>()
        .AddSingleton<Servicios.ILanzadorDeArchivos, Dobles.LanzadorSimulado>()
        .AddSingleton<Servicios.ISelectorDeImagenes, Dobles.SelectorDeImagenesSimulado>()
        .AddSingleton<Servicios.IAppearanceRenderer, Dobles.RenderizadorSimulado>()
        .AddSingleton<Core.Firma.IAparienciaStore, Dobles.AparienciaEnMemoria>()
        .AddSingleton<Servicios.IRutasDeUsuario>(new Dobles.RutasSimuladas("."))
        .AddSingleton<Ajustes.ISettingsStore>(new Dobles.AlmacenDeAjustesSimulado())
        .AddSingleton<Servicios.IVersionDelProducto>(new Dobles.VersionSimulada("0.1.0"))
        .AddSingleton<Servicios.IAbridorDeEnlaces, Dobles.AbridorDeEnlacesSimulado>()
        .AddSingleton<Servicios.IServicioDeTema, Dobles.ServicioDeTemaSimulado>()
        .AddSingleton<Navegacion.INavigationService, Dobles.NavegacionSimulada>(sp => new Dobles.NavegacionSimulada(sp.GetRequiredService));

    [Fact]
    public void La_composicion_compartida_resuelve_los_ViewModels_del_flujo_de_firmar()
    {
        using var proveedor = ConServiciosDePlataforma(new ServiceCollection().AddFirmath<ITextPdfEngine>())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(proveedor.GetRequiredService<Mesa.MesaViewModel>());
        Assert.NotNull(proveedor.GetRequiredService<Importar.ImportarCertificadoViewModel>());
        Assert.NotNull(proveedor.GetRequiredService<Confirmar.ConfirmarViewModel>());
        Assert.NotNull(proveedor.GetRequiredService<Firmado.FirmadoViewModel>());
        Assert.NotNull(proveedor.GetRequiredService<Legal.AceptacionViewModel>());
        Assert.NotNull(proveedor.GetRequiredService<Ajustes.AjustesViewModel>());
    }

    [Fact]
    public void El_registro_de_Presentation_se_puede_encadenar()
    {
        var servicios = new ServiceCollection();

        Assert.Same(servicios, servicios.AddFirmathPresentation());
    }

    [Fact]
    public void La_composicion_compartida_de_las_apps_registra_el_motor_elegido_y_se_valida()
    {
        using var proveedor = ConServiciosDePlataforma(new ServiceCollection().AddFirmath<ITextPdfEngine>())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.IsType<ITextPdfEngine>(proveedor.GetRequiredService<IPdfEngine>());
    }

    [Fact]
    public void La_composicion_compartida_resuelve_los_casos_de_uso_de_firmar()
    {
        using var proveedor = ConServiciosDePlataforma(new ServiceCollection().AddFirmath<ITextPdfEngine>())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(proveedor.GetRequiredService<ImportarCertificado>());
        Assert.NotNull(proveedor.GetRequiredService<ColocarFirma>());
        Assert.NotNull(proveedor.GetRequiredService<FirmarDocumento>());
    }
}
