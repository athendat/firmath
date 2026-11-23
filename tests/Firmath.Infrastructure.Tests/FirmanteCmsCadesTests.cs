// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

using Firmath.Core.Pdf;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Pruebas.Comun;

namespace Firmath.Infrastructure.Tests;

public sealed class FirmanteCmsCadesTests
{
    [Fact]
    public void El_CMS_incluye_los_intermedios_del_p12_y_signing_certificate_v2_sin_signing_time()
    {
        var p12 = CertificadosDePrueba.Pkcs12(TipoClave.P384, conIntermedio: true);
        using var c = new LectorPkcs12().Leer(p12, CertificadosDePrueba.Contrasena).Certificado!;
        var datos = "bytes del ByteRange"u8.ToArray();

        var der = new FirmanteCmsCades().Firmar(datos, c, AlgoritmoHash.Sha384);

        var cms = new SignedCms(new ContentInfo(datos), detached: true);
        cms.Decode(der);
        cms.CheckSignature(verifySignatureOnly: true);
        Assert.Single(c.Intermedios);
        Assert.Equal(
            new[] { c.Certificado.Thumbprint, c.Intermedios[0].Thumbprint }.Order(),
            cms.Certificates.Select(x => x.Thumbprint).Order());
        var si = cms.SignerInfos[0];
        Assert.Equal(VerificadorIndependiente.OidSha384, si.DigestAlgorithm.Value);
        var atributos = si.SignedAttributes.Cast<CryptographicAttributeObject>().Select(a => a.Oid.Value).ToList();
        Assert.Contains(VerificadorIndependiente.OidSigningCertificateV2, atributos);
        Assert.DoesNotContain(VerificadorIndependiente.OidSigningTime, atributos);
    }

    [Fact]
    public void Signing_certificate_v2_lleva_la_huella_del_certificado_firmante()
    {
        using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;

        var der = new FirmanteCmsCades().Firmar([1, 2, 3], c, AlgoritmoHash.Sha256);

        var cms = new SignedCms(new ContentInfo([1, 2, 3]), detached: true);
        cms.Decode(der);
        var attr = cms.SignerInfos[0].SignedAttributes.Cast<CryptographicAttributeObject>()
            .Single(a => a.Oid.Value == VerificadorIndependiente.OidSigningCertificateV2);
        var valor = attr.Values[0].RawData;
        Assert.True(valor.AsSpan().IndexOf(SHA256.HashData(c.Certificado.RawData)) > 0, "Falta la huella SHA-256 del firmante.");
    }
}
