// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using MiPdf.Signatures;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.Utilities.Collections;
using Org.BouncyCastle.X509;

namespace MiPdfEval;

/// <summary>
/// TSA RFC 3161 falsa y local (BouncyCastle TimeStampResponseGenerator), enchufada en el gancho <see cref="ITimestampClient"/> de miPDFlib.
/// No hay red: la petición se construye y se responde en memoria.
/// </summary>
public sealed class TsaFalsa : ITimestampClient
{
    readonly Org.BouncyCastle.Crypto.AsymmetricKeyParameter _clave;
    readonly Org.BouncyCastle.X509.X509Certificate _certBc;
    long _serie = 1;

    public X509Certificate2 Certificado { get; }
    public int Peticiones { get; private set; }
    public bool Fallar { get; set; }

    public TsaFalsa()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=TSA falsa FIRMATH, O=Pruebas FIRMATH, C=CU", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.8") }, true)); // id-kp-timeStamping
        using var c = req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(1));
        Certificado = X509CertificateLoader.LoadCertificate(c.RawData);
        _certBc = new X509CertificateParser().ReadCertificate(c.RawData);
        _clave = DotNetUtilities.GetRsaKeyPair(rsa).Private;
    }

    public byte[] GetTimestampToken(byte[] hash, HashAlgorithmName hashAlgorithm)
    {
        Peticiones++;
        if (Fallar) throw new HttpRequestException("TSA falsa: sin conexión (simulado).");
        var oid = hashAlgorithm.Name switch
        {
            "SHA256" => TspAlgorithms.Sha256,
            "SHA384" => TspAlgorithms.Sha384,
            "SHA512" => TspAlgorithms.Sha512,
            _ => throw new NotSupportedException(hashAlgorithm.Name),
        };
        var reqGen = new TimeStampRequestGenerator();
        reqGen.SetCertReq(true);
        var peticion = reqGen.Generate(oid, hash, BigInteger.ValueOf(Random.Shared.NextInt64(1, long.MaxValue)));

        var tokenGen = new TimeStampTokenGenerator(_clave, _certBc, TspAlgorithms.Sha256, "1.3.6.1.4.1.99999.1");
        tokenGen.SetCertificates(CollectionUtilities.CreateStore(new[] { _certBc }));
        var respGen = new TimeStampResponseGenerator(tokenGen, TspAlgorithms.Allowed);
        var respuesta = respGen.Generate(peticion, BigInteger.ValueOf(_serie++), DateTime.UtcNow);
        respuesta.Validate(peticion);
        return respuesta.TimeStampToken.GetEncoded();
    }
}

/// <summary>Fuente de revocación sin red: no aporta OCSP ni CRL (solo sirve para que PdfLtv escriba los certificados en el /DSS).</summary>
public sealed class SinRevocacion : IRevocationSource
{
    public IReadOnlyList<X509Certificate2> GetIssuers(X509Certificate2 certificate) => [];
    public byte[]? GetOcspResponse(X509Certificate2 certificate, X509Certificate2 issuer) => null;
    public IReadOnlyList<byte[]> GetCrls(X509Certificate2 certificate) => [];
}
