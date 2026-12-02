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

/// <summary>Reglas de FirmarDocumento que no dependen del PDF: firma encima de otra (ADR 0003) y que la firma no consulta la revocación (ADR 0006).</summary>
public sealed class FirmarDocumentoReglasTests : IDisposable
{
    private readonly Entorno e = new();
    private readonly MiPdfEngine motor = new();

    public void Dispose() => e.Dispose();

    private ResultadoDeFirma Firmar(Func<CertificadoAbierto, SolicitudDeFirma> solicitud)
    {
        using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;
        var casoDeUso = new FirmarDocumento(motor, new FirmanteCmsCades(), new VerificadorDeCms(), new TsaQueNoSeUsa(), new RelojFijo(), new AlmacenDeColocacionEnMemoria());
        return casoDeUso.Ejecutar(solicitud(c));
    }

    [Fact]
    public void Firmar_no_consulta_la_revocacion_del_firmante_y_firma_igualmente()
    {
        var r = Firmar(c => new SolicitudDeFirma(e.Pdf(), e.Ruta("firmado.pdf"), c));

        Assert.Null(r.Error);
        Assert.True(File.Exists(e.Ruta("firmado.pdf")));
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
