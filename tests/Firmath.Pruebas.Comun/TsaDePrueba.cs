using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using MiPdf.Signatures;

using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.Utilities.Collections;
using Org.BouncyCastle.X509;

namespace Firmath.Pruebas.Comun;

/// <summary>
/// Servicio de sellado RFC 3161 local, en memoria y sin red (BouncyCastle <see cref="TimeStampResponseGenerator"/>).
/// La hora del sello es <see cref="Hora"/> (por defecto, la actual).
/// </summary>
public sealed class TsaDePrueba : ITimestampClient
{
    private readonly Org.BouncyCastle.Crypto.AsymmetricKeyParameter clave;
    private readonly Org.BouncyCastle.X509.X509Certificate certBc;
    private long serie = 1;

    public TsaDePrueba()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=TSA de prueba FIRMATH, O=Pruebas FIRMATH, C=CU", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.8")], true));
        using var c = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddYears(-10), DateTimeOffset.UtcNow.AddYears(10));
        Certificado = X509CertificateLoader.LoadCertificate(c.RawData);
        certBc = new X509CertificateParser().ReadCertificate(c.RawData);
        clave = DotNetUtilities.GetRsaKeyPair(rsa).Private;
    }

    public X509Certificate2 Certificado { get; }

    /// <summary>Hora que garantiza el sello; null = la actual.</summary>
    public DateTimeOffset? Hora { get; set; }

    public int Peticiones { get; private set; }

    /// <summary>Token RFC 3161 (DER) sobre <paramref name="huella"/>.</summary>
    public byte[] Sellar(byte[] huella, HashAlgorithmName hash)
    {
        Peticiones++;
        var oid = hash.Name switch
        {
            "SHA256" => TspAlgorithms.Sha256,
            "SHA384" => TspAlgorithms.Sha384,
            "SHA512" => TspAlgorithms.Sha512,
            _ => throw new NotSupportedException(hash.Name),
        };
        var reqGen = new TimeStampRequestGenerator();
        reqGen.SetCertReq(true);
        var peticion = reqGen.Generate(oid, huella, BigInteger.ValueOf(Random.Shared.NextInt64(1, long.MaxValue)));
        var tokenGen = new TimeStampTokenGenerator(clave, certBc, TspAlgorithms.Sha256, "1.3.6.1.4.1.99999.1");
        tokenGen.SetCertificates(CollectionUtilities.CreateStore([certBc]));
        var respuesta = new TimeStampResponseGenerator(tokenGen, TspAlgorithms.Allowed)
            .Generate(peticion, BigInteger.ValueOf(serie++), (Hora ?? DateTimeOffset.UtcNow).UtcDateTime);
        respuesta.Validate(peticion);
        return respuesta.TimeStampToken.GetEncoded();
    }

    byte[] ITimestampClient.GetTimestampToken(byte[] hash, HashAlgorithmName hashAlgorithm) => Sellar(hash, hashAlgorithm);
}
