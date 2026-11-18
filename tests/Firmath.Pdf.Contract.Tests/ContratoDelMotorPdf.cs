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
