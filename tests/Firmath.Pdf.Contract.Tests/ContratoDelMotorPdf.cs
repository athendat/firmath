using Firmath.Core.Certificados;
using Firmath.Core.Pdf;
using Firmath.Infrastructure.Cms;
using Firmath.Pruebas.Comun;

namespace Firmath.Pdf.Contract.Tests;

/// <summary>
/// Batería abstracta de contrato de <see cref="IPdfEngine"/> (ADR 0003): todo motor debe superarla.
/// Cada motor la hereda e implementa <see cref="CrearMotor"/>. Las firmas se comprueban siempre con el
/// verificador independiente, nunca con el veredicto del motor.
/// </summary>
public abstract class ContratoDelMotorPdf : IDisposable
{
    private readonly Entorno e = new();
    private readonly FirmanteCmsCades cms = new();

    protected abstract IPdfEngine CrearMotor();

    public void Dispose()
    {
        e.Dispose();
        GC.SuppressFinalize(this);
    }

    private PeticionDeFirmaPdf Peticion(string origen, string destino, CertificadoAbierto c, AlgoritmoHash hash = AlgoritmoHash.Sha256) =>
        new(origen, destino, hash, datos => cms.Firmar(datos, c, hash)) { CertificadoFirmante = c.Certificado.RawData };

    [Fact]
    public void Firma_invisible_incremental_PAdES_que_el_verificador_independiente_da_por_integra()
    {
        using var c = Abrir(Certificados.Pkcs12());
        var original = e.Pdf();
        var antes = File.ReadAllBytes(original);
        var destino = e.Ruta("invisible.pdf");

        CrearMotor().Firmar(Peticion(original, destino, c));

        Assert.Equal(antes, File.ReadAllBytes(original));
        var firmado = File.ReadAllBytes(destino);
        Assert.True(firmado.AsSpan(0, antes.Length).SequenceEqual(antes), "El firmado debe empezar con los bytes del original.");
        Assert.Contains("/ETSI.CAdES.detached", System.Text.Encoding.Latin1.GetString(firmado, antes.Length, firmado.Length - antes.Length), StringComparison.Ordinal);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(firmado));
        Assert.True(ind.Integra, ind.Error);
        Assert.True(ind.CubreTodo);
        Assert.Contains(VerificadorIndependiente.OidSigningCertificateV2, ind.AtributosFirmados);
        Assert.DoesNotContain(VerificadorIndependiente.OidSigningTime, ind.AtributosFirmados);
        Assert.DoesNotContain("/Subtype /Image", System.Text.Encoding.Latin1.GetString(firmado), StringComparison.Ordinal);
    }

    [Fact]
    public void Abrir_informa_de_las_paginas_con_su_MediaBox_CropBox_y_rotacion()
    {
        var ruta = e.Pdf(paginas: 2, rotacion: 90, cropBox: (50, 100, 562, 742));

        var doc = CrearMotor().Abrir(ruta);

        Assert.Equal([1, 2], doc.Paginas.Select(p => p.Numero));
        Assert.All(doc.Paginas, p =>
        {
            Assert.Equal(new CajaPdf(0, 0, 612, 792), p.MediaBox);
            Assert.Equal(new CajaPdf(50, 100, 562, 742), p.CropBox);
            Assert.Equal(90, p.Rotacion);
        });
        Assert.Empty(doc.CamposDeFirma);
        Assert.Equal(NivelDocMdp.SinCertificacion, doc.DocMdp);
    }

    [Fact]
    public void Firma_visible_con_PNG_en_la_pagina_y_el_rectangulo_pedidos()
    {
        using var c = Abrir(Certificados.Pkcs12());
        var original = e.Pdf(paginas: 3);
        var destino = e.Ruta("visible.pdf");
        var rect = CajaPdf.DesdeTamano(72, 100, 200, 70);

        CrearMotor().Firmar(Peticion(original, destino, c) with { Colocacion = new Colocacion(2, rect), AparienciaPng = Entorno.Png() });

        var bytes = File.ReadAllBytes(destino);
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(bytes)).Integra);
        Assert.Matches(@"/Subtype\s*/Image", System.Text.Encoding.Latin1.GetString(bytes));
        var campo = Assert.Single(CrearMotor().Abrir(destino).CamposDeFirma);
        Assert.True(campo.Firmado);
        Assert.Equal(2, campo.Pagina);
        Assert.Equal(rect, Redondear(campo.Rectangulo!.Value));
    }

    [Fact]
    public void Una_firma_invisible_aparece_como_campo_firmado_sin_pagina()
    {
        using var c = Abrir(Certificados.Pkcs12());
        var destino = e.Ruta("invisible.pdf");

        CrearMotor().Firmar(Peticion(e.Pdf(), destino, c));

        var campo = Assert.Single(CrearMotor().Abrir(destino).CamposDeFirma);
        Assert.True(campo.Firmado);
        Assert.Equal(0, campo.Pagina);
        Assert.Null(campo.Rectangulo);
    }

    private static CajaPdf Redondear(CajaPdf r) =>
        new(Math.Round(r.Izquierda, 2), Math.Round(r.Abajo, 2), Math.Round(r.Derecha, 2), Math.Round(r.Arriba, 2));

    private static CertificadoAbierto Abrir(byte[] pkcs12)
    {
        var c = Certificados.Cargar(pkcs12);
        return new CertificadoAbierto(c, []);
    }
}

public sealed class ContratoDeMiPdfEngine : ContratoDelMotorPdf
{
    protected override IPdfEngine CrearMotor() => new MiPdf.MiPdfEngine();
}
