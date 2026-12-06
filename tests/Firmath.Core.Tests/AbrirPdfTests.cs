// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;
using Firmath.Pruebas.Comun;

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

        public byte[] DecryptToMemory(string path, string pdfPassword) => throw new NotSupportedException();
    }

    [Fact]
    public void Un_pdf_que_se_abre_bien_no_tiene_fallo()
    {
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [], NivelDocMdp.SinCertificacion));

        Assert.Null(new AbrirPdf(motor).Ejecutar("a.pdf", null).Fallo);
    }

    [Fact]
    public void Un_pdf_reparado_sin_firmas_se_abre_sin_fallo()
    {
        using var e = new Entorno();
        var documento = new DocumentoPdf([], [], NivelDocMdp.SinCertificacion) { Reparado = true };

        var r = new AbrirPdf(new MotorQueDevuelve(documento)).Ejecutar(e.Pdf(), null);

        Assert.Null(r.Fallo);
        Assert.Same(documento, r.Documento);
    }

    [Fact]
    public void Un_pdf_reparado_con_un_campo_firmado_cuenta_como_danado()
    {
        using var e = new Entorno();
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [new CampoDeFirmaPdf("Firma1", 0, null, true)], NivelDocMdp.SinCertificacion) { Reparado = true });

        Assert.Equal(FalloPdf.Danado, new AbrirPdf(motor).Ejecutar(e.Pdf(), null).Fallo);
    }

    [Fact]
    public void Un_pdf_reparado_con_una_certificacion_cuenta_como_danado()
    {
        using var e = new Entorno();
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [], NivelDocMdp.RellenarFormularios) { Reparado = true });

        Assert.Equal(FalloPdf.Danado, new AbrirPdf(motor).Ejecutar(e.Pdf(), null).Fallo);
    }

    /// <summary>Al reparar, el motor puede perder el formulario: un diccionario de firma en el archivo basta para rechazarlo.</summary>
    [Fact]
    public void Un_pdf_reparado_con_un_ByteRange_en_el_archivo_cuenta_como_danado_aunque_el_motor_no_vea_campos()
    {
        using var e = new Entorno();
        var ruta = e.Ruta("con-firma.pdf");
        File.WriteAllBytes(ruta, [.. Entorno.PdfMinimo(), .. "9 0 obj\n<< /Type /Sig /ByteRange [0 10 20 30] >>\nendobj\n"u8]);
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [], NivelDocMdp.SinCertificacion) { Reparado = true });

        Assert.Equal(FalloPdf.Danado, new AbrirPdf(motor).Ejecutar(ruta, null).Fallo);
    }

    [Fact]
    public void Un_pdf_reparado_que_no_se_puede_leer_para_buscar_firmas_cuenta_como_danado()
    {
        var motor = new MotorQueDevuelve(new DocumentoPdf([], [], NivelDocMdp.SinCertificacion) { Reparado = true });

        Assert.Equal(FalloPdf.Danado, new AbrirPdf(motor).Ejecutar("no-existe.pdf", null).Fallo);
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
