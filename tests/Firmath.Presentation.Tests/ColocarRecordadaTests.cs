// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>S3 de «Recordar dónde coloco la firma»: Colocar, Confirmar y Firmado con el Core y el motor reales.</summary>
public sealed class ColocarRecordadaTests : IDisposable
{
    private readonly Escenario _e = ConRenderizadorDeFirma(new());

    /// <summary>El firmado dibuja la apariencia con un PNG real (el de la Colocar usa la proporción por defecto).</summary>
    private static Escenario ConRenderizadorDeFirma(Escenario e)
    {
        e.Renderizador.Devolver = Entorno.Png(5, 2, new byte[5 * 2 * 4]); // 2,5: la proporción por defecto de Colocar
        return e;
    }

    public void Dispose() => _e.Dispose();

    private static async Task<ColocarViewModel> ElegirPdfAsync(Escenario e, string pdf)
    {
        e.Picker.Pdf = pdf;
        await e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ColocarViewModel>(e.Navegacion.Visible);
    }

    private static async Task<ColocarViewModel> LlegarAColocarAsync(Escenario e, string pdf)
    {
        await e.Navegacion.IniciarAsync();
        await e.ElegirCertificadoAsync();
        return await ElegirPdfAsync(e, pdf);
    }

    /// <summary>Firma la colocación tal como está y vuelve a la Mesa en Firmado.</summary>
    private static async Task FirmarAsync(Escenario e, ColocarViewModel colocar)
    {
        await colocar.ContinuarCommand.ExecuteAsync(null);
        var confirmar = Assert.IsType<ConfirmarViewModel>(e.Navegacion.Visible);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        Assert.IsType<FirmadoViewModel>(e.Navegacion.Visible);
    }

    /// <summary>Una primera firma en la página 3, con el recuerdo encendido por defecto.</summary>
    private async Task<string> FirmarEnPaginaTresAsync(string nombre)
    {
        var pdf = _e.Entorno.Pdf(nombre, paginas: 3);
        var colocar = await LlegarAColocarAsync(_e, pdf);
        await colocar.SeleccionarPaginaCommand.ExecuteAsync(3);
        colocar.ColocarEn(300, 600);
        await FirmarAsync(_e, colocar);
        return pdf;
    }

    [Fact]
    public async Task Al_abrir_un_PDF_parecido_Colocar_llega_con_la_firma_colocada_y_Continuar_activo()
    {
        var pdf = await FirmarEnPaginaTresAsync("Contrato.pdf");

        var vm = await ElegirPdfAsync(_e, pdf);

        Assert.Equal("Tu firma ya está colocada en la página 3, donde la pusiste la última vez. Puedes moverla o cambiar su tamaño.", vm.Pista);
        Assert.True(vm.HayRecuadro);
        Assert.True(vm.RecuadroVisible);
        Assert.Equal(3, vm.PaginaVisible);
        Assert.Equal((210d, 564d, 180d, 72d), (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho, vm.RecuadroAlto));
        Assert.True(vm.PuedeContinuar);
        Assert.True(vm.ContinuarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Con_otro_numero_de_paginas_Colocar_no_propone_nada()
    {
        await FirmarEnPaginaTresAsync("Contrato.pdf");

        var vm = await ElegirPdfAsync(_e, _e.Entorno.Pdf("Otro.pdf", paginas: 2));

        Assert.False(vm.HayRecuadro);
        Assert.False(vm.PuedeContinuar);
        Assert.Equal("Haz clic donde quieres que aparezca tu firma", vm.Pista);
    }

    [Fact]
    public async Task Con_el_ajuste_apagado_Colocar_no_propone_nada()
    {
        var pdf = await FirmarEnPaginaTresAsync("Contrato.pdf");
        var ajustes = _e.AlmacenAjustes.Cargar(_e.Carpeta);
        _e.AlmacenAjustes.Guardar(ajustes with { RecordarColocacion = false });

        var vm = await ElegirPdfAsync(_e, pdf);

        Assert.False(vm.HayRecuadro);
        Assert.False(vm.PuedeContinuar);
        Assert.Equal("Haz clic donde quieres que aparezca tu firma", vm.Pista);
    }

    [Fact]
    public async Task Con_el_archivo_de_ajustes_ilegible_Colocar_usa_el_recuerdo_con_los_predeterminados()
    {
        var pdf = await FirmarEnPaginaTresAsync("Contrato.pdf");
        _e.AlmacenAjustes.ErrorAlCargar = new UnauthorizedAccessException("No se puede leer ajustes.");

        var vm = await ElegirPdfAsync(_e, pdf);

        Assert.Equal("Tu firma ya está colocada en la página 3, donde la pusiste la última vez. Puedes moverla o cambiar su tamaño.", vm.Pista);
        Assert.True(vm.PuedeContinuar);
    }

    [Fact]
    public async Task En_el_telefono_la_pista_recordada_pide_arrastrarla()
    {
        using var movil = ConRenderizadorDeFirma(new Escenario(plataforma: s => s.AddSingleton<Colocar.ITextosDeColocar, Colocar.TextosDeColocarMovil>()));
        var pdf = movil.Entorno.Pdf("Contrato.pdf", paginas: 3);
        var primera = await LlegarAColocarAsync(movil, pdf);
        await primera.SeleccionarPaginaCommand.ExecuteAsync(3);
        primera.ColocarEn(300, 600);
        await FirmarAsync(movil, primera);

        var vm = await ElegirPdfAsync(movil, pdf);

        Assert.Equal("Tu firma ya está colocada en la página 3, donde la pusiste la última vez. Arrástrala si quieres moverla.", vm.Pista);
        Assert.True(vm.PuedeContinuar);
    }
}
