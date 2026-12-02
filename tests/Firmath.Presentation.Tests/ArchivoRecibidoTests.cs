// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Clasificación por bytes de un archivo recibido: un certificado (la SEQUENCE con longitud definida o indefinida) frente a lo demás.
/// </summary>
public sealed class ArchivoRecibidoTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    [Fact]
    public void Un_certificado_con_longitud_indefinida_se_reconoce_como_certificado()
    {
        var ber = CertificadosDePrueba.CodificadoEnBerIndefinido(CertificadosDePrueba.Pkcs12());
        var ruta = _entorno.Ruta("certificado-ber.p12");
        File.WriteAllBytes(ruta, ber);

        Assert.True(ArchivoRecibido.EsCertificado(ruta));
    }

    [Fact]
    public void Un_certificado_con_longitud_definida_sigue_reconociendose_como_certificado()
    {
        var ruta = _entorno.Ruta("certificado-der.p12");
        File.WriteAllBytes(ruta, CertificadosDePrueba.Pkcs12());

        Assert.True(ArchivoRecibido.EsCertificado(ruta));
    }

    [Theory]
    // 30 83 00 0A 2B 02 01 03 …: longitud larga de 3 bytes.
    [InlineData("3083000A2B0201030102")]
    // 30 84 00 00 0A 2B 02 01 03 …: longitud larga de 4 bytes; la cabecera ocupa 9 bytes.
    [InlineData("308400000A2B0201030102")]
    public void Una_SEQUENCE_con_longitud_definida_de_3_o_4_bytes_se_reconoce_como_certificado(string hex)
    {
        var ruta = _entorno.Ruta("certificado-longitud-larga.bin");
        File.WriteAllBytes(ruta, Convert.FromHexString(hex));

        Assert.True(ArchivoRecibido.EsCertificado(ruta));
    }

    [Theory]
    [InlineData("")] // vacío
    [InlineData("FFD8FFE00010")] // imagen JPEG
    [InlineData("308201")] // SEQUENCE DER truncada en la longitud
    [InlineData("3080")] // SEQUENCE BER truncada antes de la versión
    [InlineData("30800201")] // SEQUENCE BER truncada dentro de la versión
    [InlineData("3080040103")] // BER cuyo primer elemento no es un INTEGER
    [InlineData("3085020103" + "00")] // longitud de 5 bytes: no es válida para un PKCS#12
    [InlineData("3180020103")] // SET en lugar de SEQUENCE
    [InlineData("3080020102")] // versión 2 en lugar de 3
    public void Un_archivo_que_no_empieza_como_un_PKCS12_no_se_reconoce_como_certificado(string hex)
    {
        var ruta = _entorno.Ruta("no-certificado.bin");
        File.WriteAllBytes(ruta, Convert.FromHexString(hex));

        Assert.False(ArchivoRecibido.EsCertificado(ruta));
    }

    [Fact]
    public void Un_PDF_no_se_reconoce_como_certificado()
    {
        var ruta = _entorno.Pdf("Contrato.pdf");

        Assert.False(ArchivoRecibido.EsCertificado(ruta));
    }
}
