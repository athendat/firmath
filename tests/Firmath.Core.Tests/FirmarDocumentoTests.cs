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

public sealed class FirmarDocumentoTests : IDisposable
{
    private readonly Entorno e = new();
    private readonly RelojFijo reloj = new();
    private readonly MiPdfEngine motor = new();

    public void Dispose() => e.Dispose();

    private FirmarDocumento CasoDeUso() => new(motor, new FirmanteCmsCades(), new VerificadorDeCms(), new TsaQueNoSeUsa(), reloj, new AlmacenDeColocacionEnMemoria(), new RevocacionDePrueba());

    private static CertificadoAbierto Abrir(byte[] p12) =>
        new LectorPkcs12().Leer(p12, CertificadosDePrueba.Contrasena).Certificado!;

    [Theory]
    [InlineData(TipoClave.Rsa2048, AlgoritmoHash.Sha256, VerificadorIndependiente.OidSha256)]
    [InlineData(TipoClave.P256, AlgoritmoHash.Sha256, VerificadorIndependiente.OidSha256)]
    [InlineData(TipoClave.P384, AlgoritmoHash.Sha384, VerificadorIndependiente.OidSha384)]
    [InlineData(TipoClave.P521, AlgoritmoHash.Sha512, VerificadorIndependiente.OidSha512)]
    public void Elige_el_hash_segun_la_clave_del_certificado(TipoClave tipo, AlgoritmoHash esperado, string oidResumen)
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12(tipo));

        var r = CasoDeUso().Ejecutar(new SolicitudDeFirma(e.Pdf(), e.Ruta("firmado.pdf"), c));

        Assert.Null(r.Error);
        Assert.Equal(esperado, r.Hash);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(r.RutaDelFirmado!)));
        Assert.True(ind.Integra, ind.Error);
        Assert.Equal(oidResumen, ind.OidResumen);
    }

    [Fact]
    public void El_original_no_cambia_y_el_firmado_empieza_con_sus_mismos_bytes()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = e.Pdf();
        var antes = File.ReadAllBytes(original);
        var escritura = File.GetLastWriteTimeUtc(original);

        var r = CasoDeUso().Ejecutar(new SolicitudDeFirma(original, e.Ruta("Contrato_firmado.pdf"), c));

        Assert.Null(r.Error);
        Assert.Equal(e.Ruta("Contrato_firmado.pdf"), r.RutaDelFirmado);
        Assert.Equal(antes, File.ReadAllBytes(original));
        Assert.Equal(escritura, File.GetLastWriteTimeUtc(original));
        var firmado = File.ReadAllBytes(r.RutaDelFirmado!);
        Assert.True(firmado.Length > antes.Length);
        Assert.True(firmado.AsSpan(0, antes.Length).SequenceEqual(antes));
        Assert.Equal(["Contrato_firmado.pdf", "original.pdf"], Directory.GetFiles(e.Carpeta).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void Si_el_nombre_ya_existe_anade_n_sin_sobrescribir()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = e.Pdf();
        File.WriteAllText(e.Ruta("Contrato_firmado.pdf"), "ya estaba");
        var destino = e.Ruta("Contrato_firmado.pdf");

        var r2 = CasoDeUso().Ejecutar(new SolicitudDeFirma(original, destino, c));
        var r3 = CasoDeUso().Ejecutar(new SolicitudDeFirma(original, destino, c));

        Assert.Equal(e.Ruta("Contrato_firmado (2).pdf"), r2.RutaDelFirmado);
        Assert.Equal(e.Ruta("Contrato_firmado (3).pdf"), r3.RutaDelFirmado);
        Assert.Equal("ya estaba", File.ReadAllText(destino));
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(r3.RutaDelFirmado!))).Integra);
    }

    [Theory]
    [InlineData("uso", ErrorDeFirma.CertificadoSinUsoDeFirma)]
    [InlineData("vencido", ErrorDeFirma.CertificadoVencido)]
    public void Rechaza_el_certificado_sin_uso_de_firma_o_vencido_y_no_escribe_nada(string caso, ErrorDeFirma esperado)
    {
        var p12 = caso == "uso"
            ? CertificadosDePrueba.Pkcs12(uso: System.Security.Cryptography.X509Certificates.X509KeyUsageFlags.KeyEncipherment)
            : CertificadosDePrueba.Pkcs12();
        if (caso == "vencido") reloj.Ahora = DateTimeOffset.UtcNow.AddYears(3);
        using var c = Abrir(p12);
        var original = e.Pdf();

        var r = CasoDeUso().Ejecutar(new SolicitudDeFirma(original, e.Ruta("firmado.pdf"), c));

        Assert.Equal(esperado, r.Error);
        Assert.Null(r.RutaDelFirmado);
        Assert.Equal(["original.pdf"], Directory.GetFiles(e.Carpeta).Select(Path.GetFileName));
    }
}
