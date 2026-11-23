// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Formats.Asn1;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Text.RegularExpressions;

namespace Firmath.Pruebas.Comun;

/// <summary>
/// Verificador independiente portado de la demo (solo .NET, sin ninguna biblioteca PDF): para cada /ByteRange [a b c d]
/// toma los bytes [a, a+b) + [c, c+d), decodifica el CMS de /Contents y comprueba la firma con <see cref="SignedCms"/>.
/// </summary>
public static partial class VerificadorIndependiente
{
    public sealed record Resultado(long[] Rango, bool Integra, bool CubreTodo, string? Error, string[] AtributosFirmados,
                                   string? OidResumen, string? OidFirma, string[] AtributosNoFirmados, int Certificados);

    public const string OidSigningCertificateV2 = "1.2.840.113549.1.9.16.2.47";
    public const string OidSigningTime = "1.2.840.113549.1.9.5";
    public const string OidSha256 = "2.16.840.1.101.3.4.2.1";
    public const string OidSha384 = "2.16.840.1.101.3.4.2.2";
    public const string OidSha512 = "2.16.840.1.101.3.4.2.3";

    public static List<Resultado> Verificar(byte[] pdf)
    {
        var texto = Encoding.Latin1.GetString(pdf);
        var lista = new List<Resultado>();
        var vistos = new HashSet<string>();
        foreach (Match m in RangoDeBytes().Matches(texto))
        {
            var r = Enumerable.Range(1, 4).Select(i => long.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture)).ToArray();
            if (!vistos.Add(string.Join(",", r))) continue;
            long a = r[0], b = r[1], c = r[2], d = r[3];
            try
            {
                if (a + b > pdf.Length || c + d > pdf.Length || pdf[a + b] != '<' || pdf[c - 1] != '>')
                    throw new InvalidDataException("ByteRange no apunta a /Contents.");
                var firmado = new byte[b + d];
                Array.Copy(pdf, a, firmado, 0, b);
                Array.Copy(pdf, c, firmado, b, d);
                var hex = texto.Substring((int)(a + b + 1), (int)(c - a - b - 2));
                var der = new AsnReader(Convert.FromHexString(hex), AsnEncodingRules.BER).ReadEncodedValue().ToArray();
                var cms = new SignedCms(new ContentInfo(firmado), detached: true);
                cms.Decode(der);
                cms.CheckSignature(verifySignatureOnly: true);
                var si = cms.SignerInfos[0];
                lista.Add(new Resultado(r, true, c + d == pdf.Length, null,
                    si.SignedAttributes.Cast<CryptographicAttributeObject>().Select(x => x.Oid.Value!).ToArray(),
                    si.DigestAlgorithm.Value, si.SignatureAlgorithm.Value,
                    si.UnsignedAttributes.Cast<CryptographicAttributeObject>().Select(x => x.Oid.Value!).ToArray(),
                    cms.Certificates.Count));
            }
            catch (Exception ex) when (ex is CryptographicException or InvalidDataException or FormatException or AsnContentException or ArgumentException)
            {
                lista.Add(new Resultado(r, false, c + d == pdf.Length, ex.Message, [], null, null, [], 0));
            }
        }
        return lista;
    }

    [GeneratedRegex(@"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]")]
    private static partial Regex RangoDeBytes();
}
