// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;

namespace Firmath.Core.Tests;

/// <summary>Caso de uso AbrirPdf: abrir un PDF para firmarlo y decir por qué no se puede, sin textos de interfaz.</summary>
public sealed class AbrirPdfTests
{
    private sealed class MotorQueDevuelve(DocumentoPdf? documento, FalloPdf? fallo = null) : IPdfEngine
    {
        public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) =>
            fallo is { } f ? throw new PdfEngineException(f) : documento!;

        public FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null) => throw new NotSupportedException();

        public ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion) => throw new NotSupportedException();
    }

    [Fact]
    public void Un_pdf_que_se_abre_bien_no_tiene_fallo()
    {
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [], NivelDocMdp.SinCertificacion));

        Assert.Null(new AbrirPdf(motor).Ejecutar("a.pdf", null).Fallo);
    }

    [Fact]
    public void Un_pdf_reparado_cuenta_como_danado()
    {
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [], NivelDocMdp.SinCertificacion) { Reparado = true });

        Assert.Equal(FalloPdf.Danado, new AbrirPdf(motor).Ejecutar("a.pdf", null).Fallo);
    }

    [Theory]
    [InlineData(FalloPdf.Ilegible)]
    [InlineData(FalloPdf.Protegido)]
    [InlineData(FalloPdf.ContrasenaIncorrecta)]
    [InlineData(FalloPdf.Danado)]
    public void El_fallo_del_motor_se_devuelve_tal_cual(FalloPdf fallo)
    {
        var motor = new MotorQueDevuelve(null, fallo);

        Assert.Equal(fallo, new AbrirPdf(motor).Ejecutar("a.pdf", null).Fallo);
    }

    [Fact]
    public void El_resultado_trae_el_documento_abierto()
    {
        var documento = new DocumentoPdf([], [], NivelDocMdp.SinCertificacion);

        var r = new AbrirPdf(new MotorQueDevuelve(documento)).Ejecutar("a.pdf", null);

        Assert.Same(documento, r.Documento);
    }

    [Fact]
    public void Con_un_fallo_no_hay_documento()
    {
        var r = new AbrirPdf(new MotorQueDevuelve(null, FalloPdf.Ilegible)).Ejecutar("a.pdf", null);

        Assert.Null(r.Documento);
    }
}
