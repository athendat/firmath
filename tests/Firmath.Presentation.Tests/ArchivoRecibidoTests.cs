// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Clasificación por bytes de un archivo recibido: un certificado (DER o BER con longitud indefinida) frente a lo demás.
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

    [Fact]
    public void Un_PDF_una_imagen_un_archivo_vacio_o_truncado_no_se_reconocen_como_certificado()
    {
        byte[][] noCertificados =
        [
            "%PDF-1.7\n"u8.ToArray(),
            [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10],
            [],
            [0x30, 0x80],
            [0x30, 0x80, 0x02, 0x01],
            [0x30, 0x80, 0x04, 0x01, 0x03],
            [0x30, 0x85, 0x02, 0x01, 0x03, 0x00],
        ];

        foreach (var contenido in noCertificados)
        {
            var ruta = _entorno.Ruta($"no-certificado-{Guid.NewGuid():N}.bin");
            File.WriteAllBytes(ruta, contenido);

            Assert.False(ArchivoRecibido.EsCertificado(ruta), $"Se reconoció como certificado: {Convert.ToHexString(contenido)}");
        }
    }
}
