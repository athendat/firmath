// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;

namespace Firmath.Infrastructure.Cms;

/// <summary>
/// Comprobación propia del CMS con <see cref="SignedCms"/> de .NET (portada del verificador independiente de la demo):
/// firma del SignerInfo y message-digest frente a los bytes firmados, y sello de tiempo de la firma si lo hay.
/// </summary>
public sealed class VerificadorDeCms : ISignatureVerifier
{
    private const string OidSelloDeTiempo = "1.2.840.113549.1.9.16.2.14";
    private const string OidSigningTime = "1.2.840.113549.1.9.5";

    public ComprobacionDeCms Comprobar(byte[] bytesFirmados, byte[] cms)
    {
        ArgumentNullException.ThrowIfNull(bytesFirmados);
        ArgumentNullException.ThrowIfNull(cms);
        SignedCms firmado;
        SignerInfo si;
        try
        {
            // /Contents trae ceros de relleno: se toma solo el primer valor DER.
            var der = new AsnReader(cms, AsnEncodingRules.BER).ReadEncodedValue().ToArray();
            firmado = new SignedCms(new ContentInfo(bytesFirmados), detached: true);
            firmado.Decode(der);
            if (firmado.SignerInfos.Count != 1) return ComprobacionDeCms.NoIntegra;
            si = firmado.SignerInfos[0];
            si.CheckSignature(verifySignatureOnly: true);
        }
        catch (Exception ex) when (ex is CryptographicException or AsnContentException or InvalidOperationException or ArgumentException)
        {
            return ComprobacionDeCms.NoIntegra;
        }

        var oidResumen = si.DigestAlgorithm.Value;
        var sello = SelloIntegro(si);
        return new ComprobacionDeCms(true)
        {
            Firmante = si.Certificate,
            Certificados = [.. firmado.Certificates],
            Hash = oidResumen switch
            {
                "2.16.840.1.101.3.4.2.1" => AlgoritmoHash.Sha256,
                "2.16.840.1.101.3.4.2.2" => AlgoritmoHash.Sha384,
                "2.16.840.1.101.3.4.2.3" => AlgoritmoHash.Sha512,
                _ => null,
            },
            OidResumen = oidResumen,
            OidFirma = si.SignatureAlgorithm.Value,
            Huella = Huella(oidResumen, bytesFirmados),
            HoraDelSello = sello?.TokenInfo.Timestamp,
            CertificadoDeLaTsa = sello?.Certificado,
            CertificadosDelSello = sello?.Certificados ?? [],
            HoraFirmada = si.SignedAttributes.Cast<CryptographicAttributeObject>()
                .Where(a => a.Oid.Value == OidSigningTime)
                .SelectMany(a => a.Values.Cast<AsnEncodedData>())
                .Select(v => (DateTimeOffset?)new DateTimeOffset(new Pkcs9SigningTime(v.RawData).SigningTime.ToUniversalTime(), TimeSpan.Zero))
                .FirstOrDefault(),
        };
    }

    private sealed record Sello(Rfc3161TimestampTokenInfo TokenInfo, X509Certificate2 Certificado, IReadOnlyList<X509Certificate2> Certificados);

    /// <summary>
    /// El primer token RFC 3161 íntegro: su firma es correcta y su huella es la de la firma de este SignerInfo. Si no
    /// corresponde o no se lee, no hay sello. La confianza en la TSA no se decide aquí.
    /// </summary>
    private static Sello? SelloIntegro(SignerInfo si)
    {
        foreach (var atributo in si.UnsignedAttributes)
        {
            if (atributo.Oid.Value != OidSelloDeTiempo) continue;
            foreach (var valor in atributo.Values)
            {
                if (Rfc3161TimestampToken.TryDecode(valor.RawData, out var token, out _)
                    && token.VerifySignatureForSignerInfo(si, out var certificado)
                    && certificado is not null)
                    return new Sello(token.TokenInfo, certificado, [.. token.AsSignedCms().Certificates]);
            }
        }
        return null;
    }

    private static byte[]? Huella(string? oid, byte[] datos) => oid switch
    {
        "2.16.840.1.101.3.4.2.1" => SHA256.HashData(datos),
        "2.16.840.1.101.3.4.2.2" => SHA384.HashData(datos),
        "2.16.840.1.101.3.4.2.3" => SHA512.HashData(datos),
#pragma warning disable CA5350 // Solo para mostrar la huella de firmas antiguas hechas con SHA-1, no para firmar.
        "1.3.14.3.2.26" => SHA1.HashData(datos),
#pragma warning restore CA5350
        _ => null,
    };
}
