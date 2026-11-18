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
/// La hora del sello es <see cref="Hora"/> (por defecto, la actual). Sin emisor, su certificado es autofirmado (una
/// autoridad desconocida); con <see cref="PkiDePrueba.Tsa"/> lo emite el intermedio de la PKI de prueba.
/// </summary>
public sealed class TsaDePrueba : ITimestampClient
{
    private const string OidTimeStamping = "1.3.6.1.5.5.7.3.8";

    private readonly Org.BouncyCastle.Crypto.AsymmetricKeyParameter clave;
    private readonly Org.BouncyCastle.X509.X509Certificate certBc;
    private readonly List<Org.BouncyCastle.X509.X509Certificate> cadenaBc = [];
    private long serie = 1;

    public TsaDePrueba() : this(null, null) { }

    /// <param name="emisor">Certificado de la AC que emite el de la TSA (null: autofirmado).</param>
    /// <param name="claveEmisor">La clave de esa AC.</param>
    /// <param name="conUsoDeSellado">Con false, el certificado no lleva el uso extendido id-kp-timeStamping.</param>
    public TsaDePrueba(X509Certificate2? emisor, RSA? claveEmisor, bool conUsoDeSellado = true)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=TSA de prueba FIRMATH, O=Pruebas FIRMATH, C=CU", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, true));
        if (conUsoDeSellado) req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(OidTimeStamping)], true));
        var desde = DateTimeOffset.UtcNow.AddYears(-4);
        var hasta = DateTimeOffset.UtcNow.AddYears(4);
        X509Certificate2 c;
        if (emisor is null || claveEmisor is null)
        {
            c = req.CreateSelfSigned(desde, hasta);
        }
        else
        {
            req.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(emisor, true, false));
            c = req.Create(emisor.SubjectName, X509SignatureGenerator.CreateForRSA(claveEmisor, RSASignaturePadding.Pkcs1),
                desde, hasta, RandomNumberGenerator.GetBytes(8));
        }
        using (c)
        {
            Certificado = X509CertificateLoader.LoadCertificate(c.RawData);
            certBc = new X509CertificateParser().ReadCertificate(c.RawData);
        }
        cadenaBc.Add(certBc);
        if (emisor is not null) cadenaBc.Add(new X509CertificateParser().ReadCertificate(emisor.RawData));
        clave = DotNetUtilities.GetRsaKeyPair(rsa).Private;
    }

    public X509Certificate2 Certificado { get; }

    /// <summary>Hora que garantiza el sello; null = la actual.</summary>
    public DateTimeOffset? Hora { get; set; }

    /// <summary>Con true, el servicio no responde (como una TSA caída o sin red).</summary>
    public bool Fallar { get; set; }

    public int Peticiones { get; private set; }

    /// <summary>Token RFC 3161 (DER) sobre <paramref name="huella"/>.</summary>
    public byte[] Sellar(byte[] huella, HashAlgorithmName hash)
    {
        Peticiones++;
        if (Fallar) throw new HttpRequestException("TSA de prueba sin conexión");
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
        var respuesta = Responder(peticion);
        respuesta.Validate(peticion);
        return respuesta.TimeStampToken.GetEncoded();
    }

    /// <summary>
    /// Lo que respondería por HTTP en <c>application/timestamp-reply</c>: una TimeStampResp (DER) a una TimeStampReq (DER).
    /// </summary>
    public byte[] Responder(byte[] peticionDer)
    {
        Peticiones++;
        if (Fallar) throw new HttpRequestException("TSA de prueba sin conexión");
        return Responder(new TimeStampRequest(peticionDer)).GetEncoded();
    }

    private TimeStampResponse Responder(TimeStampRequest peticion)
    {
        var tokenGen = new TimeStampTokenGenerator(clave, certBc, TspAlgorithms.Sha256, "1.3.6.1.4.1.99999.1");
        tokenGen.SetCertificates(CollectionUtilities.CreateStore(cadenaBc));
        return new TimeStampResponseGenerator(tokenGen, TspAlgorithms.Allowed)
            .Generate(peticion, BigInteger.ValueOf(serie++), (Hora ?? DateTimeOffset.UtcNow).UtcDateTime);
    }

    byte[] ITimestampClient.GetTimestampToken(byte[] hash, HashAlgorithmName hashAlgorithm) => Sellar(hash, hashAlgorithm);
}
