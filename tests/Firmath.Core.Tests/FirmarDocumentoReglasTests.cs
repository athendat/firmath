// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.MiPdf;
using Firmath.Pruebas.Comun;

namespace Firmath.Core.Tests;

/// <summary>Reglas de FirmarDocumento que no dependen del PDF: revocación del firmante (historia 54) y firma encima de otra (ADR 0003).</summary>
public sealed class FirmarDocumentoReglasTests : IDisposable
{
    private readonly Entorno e = new();
    private readonly MiPdfEngine motor = new();
    private readonly RevocacionDePrueba revocacion = new();

    public void Dispose() => e.Dispose();

    private ResultadoDeFirma Firmar(Func<CertificadoAbierto, SolicitudDeFirma> solicitud)
    {
        using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;
        var casoDeUso = new FirmarDocumento(motor, new FirmanteCmsCades(), new VerificadorDeCms(), new TsaQueNoSeUsa(), new RelojFijo(), new AlmacenDeColocacionEnMemoria(), revocacion);
        return casoDeUso.Ejecutar(solicitud(c));
    }

    [Fact]
    public void Un_certificado_revocado_no_firma_y_se_da_como_certificado_que_ya_no_sirve()
    {
        revocacion.Estado = EstadoDeRevocacion.Revocado;

        var r = Firmar(c => new SolicitudDeFirma(e.Pdf(), e.Ruta("firmado.pdf"), c) { ComprobarEnLinea = true });

        Assert.Equal(ErrorDeFirma.CertificadoVencido, r.Error);
        Assert.Null(r.RutaDelFirmado);
        Assert.Equal(true, revocacion.Permitida);
        Assert.False(File.Exists(e.Ruta("firmado.pdf")));
    }

    [Theory]
    [InlineData(EstadoDeRevocacion.NoComprobado)]
    [InlineData(EstadoDeRevocacion.NoRevocado)]
    public void Si_la_revocacion_es_desconocida_o_no_hay_red_se_firma(EstadoDeRevocacion estado)
    {
        revocacion.Estado = estado;

        var r = Firmar(c => new SolicitudDeFirma(e.Pdf(), e.Ruta("firmado.pdf"), c) { ComprobarEnLinea = true });

        Assert.Null(r.Error);
        Assert.Equal(1, revocacion.Consultas);
        Assert.True(File.Exists(e.Ruta("firmado.pdf")));
    }

    [Fact]
    public void Con_el_ajuste_apagado_no_se_comprueba_la_revocacion()
    {
        revocacion.Estado = EstadoDeRevocacion.Revocado;

        var r = Firmar(c => new SolicitudDeFirma(e.Pdf(), e.Ruta("firmado.pdf"), c) { ComprobarEnLinea = false });

        Assert.Null(r.Error);
        Assert.Equal(0, revocacion.Consultas);
    }

    [Fact]
    public void Firmar_con_una_firma_visible_encima_de_otra_se_rechaza_sin_escribir_nada()
    {
        var original = e.Pdf(paginas: 1);
        var primera = new Colocacion(1, CajaPdf.DesdeTamano(72, 600, 200, 70));
        var uno = Firmar(c => new SolicitudDeFirma(original, e.Ruta("uno.pdf"), c) { Colocacion = primera, AparienciaPng = Entorno.Png() });
        Assert.Null(uno.Error);

        var encima = new Colocacion(1, CajaPdf.DesdeTamano(150, 620, 200, 70));
        var r = Firmar(c => new SolicitudDeFirma(uno.RutaDelFirmado!, e.Ruta("dos.pdf"), c) { Colocacion = encima, AparienciaPng = Entorno.Png() });

        Assert.Equal(ErrorDeFirma.EncimaDeOtraFirma, r.Error);
        Assert.False(File.Exists(e.Ruta("dos.pdf")));

        var aparte = new Colocacion(1, CajaPdf.DesdeTamano(72, 400, 200, 70));
        var ok = Firmar(c => new SolicitudDeFirma(uno.RutaDelFirmado!, e.Ruta("tres.pdf"), c) { Colocacion = aparte, AparienciaPng = Entorno.Png() });
        Assert.Null(ok.Error);
    }
}
