// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.MiPdf;
using Firmath.Pruebas.Comun;

namespace Firmath.Core.Tests;

public sealed class ColocarFirmaTests : IDisposable
{
    private readonly Entorno e = new();
    private readonly MiPdfEngine motor = new();
    private readonly ColocarFirma colocar = new(new AlmacenDeColocacionEnMemoria());

    public void Dispose() => e.Dispose();

    private string Firmar(string original, string destino, Colocacion? colocacion)
    {
        using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;
        var r = new FirmarDocumento(motor, new FirmanteCmsCades(), new VerificadorDeCms(), new TsaQueNoSeUsa(), new RelojFijo(), new AlmacenDeColocacionEnMemoria(), new RevocacionDePrueba())
            .Ejecutar(new SolicitudDeFirma(original, destino, c) { Colocacion = colocacion, AparienciaPng = Entorno.Png() });
        Assert.Null(r.Error);
        return r.RutaDelFirmado!;
    }

    // Valores esperados calculados a mano a partir de la geometría (vista con origen arriba a la izquierda).
    public static TheoryData<int, (double, double, double, double)?, CajaPdf> Paginas => new()
    {
        // CropBox [50 100 562 742], sin rotar: x = 50 + 60; y = 100 + 642 − (80 + 60).
        { 0, (50, 100, 562, 742), new CajaPdf(110, 602, 290, 662) },
        // Girada 90°, MediaBox 612×792 (vista 792×612): la x de la vista va hacia arriba en el espacio de usuario.
        { 90, null, new CajaPdf(80, 60, 140, 240) },
    };

    [Theory]
    [MemberData(nameof(Paginas))]
    public void La_firma_visible_queda_donde_se_coloco_con_CropBox_distinto_o_pagina_girada(
        int rotacion, (double, double, double, double)? cropBox, CajaPdf esperado)
    {
        var original = e.Pdf(paginas: 1, rotacion: rotacion, cropBox: cropBox);

        var r = colocar.Ejecutar(motor.Abrir(original), 1, new AreaEnPagina(60, 80, 180, 60));

        Assert.Null(r.Error);
        Assert.Equal(new Colocacion(1, esperado), r.Colocacion);
        var firmado = Firmar(original, e.Ruta("firmado.pdf"), r.Colocacion);
        var campo = Assert.Single(motor.Abrir(firmado).CamposDeFirma);
        Assert.Equal(1, campo.Pagina);
        Assert.Equal(esperado, Redondear(campo.Rectangulo!.Value));
    }

    [Fact]
    public void No_se_puede_colocar_encima_de_una_firma_existente()
    {
        var original = e.Pdf(paginas: 2, rotacion: 90);
        var primera = colocar.Ejecutar(motor.Abrir(original), 1, new AreaEnPagina(72, 100, 200, 70));
        var firmado = Firmar(original, e.Ruta("uno.pdf"), primera.Colocacion);
        var doc = motor.Abrir(firmado);

        var encima = colocar.Ejecutar(doc, 1, new AreaEnPagina(150, 140, 200, 70));
        var otraPagina = colocar.Ejecutar(doc, 2, new AreaEnPagina(150, 140, 200, 70));
        var tocandoElBorde = colocar.Ejecutar(doc, 1, new AreaEnPagina(272, 100, 100, 70));

        Assert.Equal(ErrorDeColocacion.EncimaDeOtraFirma, encima.Error);
        Assert.Null(encima.Colocacion);
        Assert.Null(otraPagina.Error);
        Assert.Null(tocandoElBorde.Error);
    }

    [Fact]
    public void Una_certificacion_DocMDP_P1_bloquea_la_firma_visible_e_invisible()
    {
        var certificado = e.Ruta("certificado.pdf");
        Fixtures.CertificarSinCambios(e.Pdf(), certificado);
        var doc = motor.Abrir(certificado);

        Assert.Equal(ErrorDeColocacion.NoAdmiteMasFirmas, colocar.Ejecutar(doc, 1, new AreaEnPagina(72, 100, 200, 70)).Error);
        Assert.Equal(ErrorDeColocacion.NoAdmiteMasFirmas, colocar.Invisible(doc).Error);

        using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;
        var r = new FirmarDocumento(motor, new FirmanteCmsCades(), new VerificadorDeCms(), new TsaQueNoSeUsa(), new RelojFijo(), new AlmacenDeColocacionEnMemoria(), new RevocacionDePrueba())
            .Ejecutar(new SolicitudDeFirma(certificado, e.Ruta("firmado.pdf"), c));
        Assert.Equal(ErrorDeFirma.NoAdmiteMasFirmas, r.Error);
        Assert.False(File.Exists(e.Ruta("firmado.pdf")));
    }

    [Fact]
    public void Una_certificacion_P2_admite_otra_firma()
    {
        var certificado = e.Ruta("certificado.pdf");
        Fixtures.CertificarRellenarFormularios(e.Pdf(), certificado);

        Assert.Null(colocar.Invisible(motor.Abrir(certificado)).Error);
        var firmado = Firmar(certificado, e.Ruta("firmado.pdf"), null);
        Assert.All(VerificadorIndependiente.Verificar(File.ReadAllBytes(firmado)), f => Assert.True(f.Integra, f.Error));
    }

    [Fact]
    public void Rechaza_una_pagina_que_no_existe_y_un_area_vacia()
    {
        var doc = motor.Abrir(e.Pdf(paginas: 2));

        Assert.Equal(ErrorDeColocacion.PaginaInexistente, colocar.Ejecutar(doc, 3, new AreaEnPagina(72, 100, 200, 70)).Error);
        Assert.Equal(ErrorDeColocacion.AreaVacia, colocar.Ejecutar(doc, 1, new AreaEnPagina(72, 100, 0, 70)).Error);
    }

    private static CajaPdf Redondear(CajaPdf r) =>
        new(Math.Round(r.Izquierda, 2), Math.Round(r.Abajo, 2), Math.Round(r.Derecha, 2), Math.Round(r.Arriba, 2));
}
