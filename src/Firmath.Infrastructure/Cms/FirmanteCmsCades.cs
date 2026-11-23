// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Certificados;
using Firmath.Core.Pdf;

namespace Firmath.Infrastructure.Cms;

/// <summary>
/// CMS <c>ETSI.CAdES.detached</c> (PAdES B-B) con <see cref="SignedCms"/> de .NET: content-type, message-digest y
/// signing-certificate-v2 firmados, sin signing-time, con el certificado del firmante y los intermedios del .p12.
/// </summary>
public sealed class FirmanteCmsCades : IFirmanteCms
{
    private const string OidSigningCertificateV2 = "1.2.840.113549.1.9.16.2.47";

    public byte[] Firmar(byte[] bytesFirmados, CertificadoAbierto certificado, AlgoritmoHash hash)
    {
        ArgumentNullException.ThrowIfNull(bytesFirmados);
        ArgumentNullException.ThrowIfNull(certificado);
        var propio = certificado.Certificado;
        var cms = new SignedCms(new ContentInfo(bytesFirmados), detached: true);
        var firmante = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, propio)
        {
            DigestAlgorithm = new Oid(OidDe(hash)),
            IncludeOption = X509IncludeOption.EndCertOnly,
        };
        var intermedios = certificado.Intermedios
            .Where(i => i.Thumbprint != propio.Thumbprint)
            .DistinctBy(i => i.Thumbprint)
            .ToArray();
        firmante.Certificates.AddRange(intermedios);
        firmante.SignedAttributes.Add(new AsnEncodedData(OidSigningCertificateV2, SigningCertificateV2(propio, hash)));
        cms.ComputeSignature(firmante, silent: true);
        return cms.Encode();
    }

    private static string OidDe(AlgoritmoHash hash) => hash switch
    {
        AlgoritmoHash.Sha384 => "2.16.840.1.101.3.4.2.2",
        AlgoritmoHash.Sha512 => "2.16.840.1.101.3.4.2.3",
        _ => "2.16.840.1.101.3.4.2.1",
    };

    /// <summary>
    /// SigningCertificateV2 ::= SEQUENCE { certs SEQUENCE OF ESSCertIDv2 } (RFC 5035);
    /// ESSCertIDv2 ::= SEQUENCE { hashAlgorithm DEFAULT sha256, certHash OCTET STRING, issuerSerial IssuerSerial }.
    /// </summary>
    private static byte[] SigningCertificateV2(X509Certificate2 c, AlgoritmoHash hash)
    {
        byte[] huella = hash switch
        {
            AlgoritmoHash.Sha384 => SHA384.HashData(c.RawData),
            AlgoritmoHash.Sha512 => SHA512.HashData(c.RawData),
            _ => SHA256.HashData(c.RawData),
        };
        var w = new AsnWriter(AsnEncodingRules.DER);
        using (w.PushSequence())
        using (w.PushSequence())
        using (w.PushSequence())
        {
            if (hash != AlgoritmoHash.Sha256)
            {
                using (w.PushSequence()) w.WriteObjectIdentifier(OidDe(hash));
            }
            w.WriteOctetString(huella);
            using (w.PushSequence())
            {
                using (w.PushSequence())
                using (w.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 4, true)))
                {
                    w.WriteEncodedValue(c.IssuerName.RawData);
                }
                w.WriteInteger(c.SerialNumberBytes.Span);
            }
        }
        return w.Encode();
    }
}
