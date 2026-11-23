// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;

namespace Firmath.Pruebas.Comun;

/// <summary>Lo que responde el OCSP de prueba sobre un certificado.</summary>
public enum EstadoOcsp { Bueno, Revocado, Desconocido }

/// <summary>
/// PKI de prueba generada en memoria: una raíz autofirmada (el ancla), un intermedio que cuelga de ella y las hojas que
/// emite el intermedio. Imita la forma de la PKI cubana (raíz nacional → AC de XETID → titular). Nunca certificados reales.
/// </summary>
public sealed class PkiDePrueba : IDisposable
{
    private readonly RSA claveRaiz = RSA.Create(2048);
    private readonly RSA claveIntermedio = RSA.Create(2048);

    public PkiDePrueba(string nombre = "Prueba")
    {
        var desde = DateTimeOffset.UtcNow.AddYears(-5);
        var hasta = DateTimeOffset.UtcNow.AddYears(5);
        var reqRaiz = PeticionDeAc($"CN=Raiz de prueba {nombre}, O=Pruebas FIRMATH, C=CU", claveRaiz);
        Raiz = reqRaiz.CreateSelfSigned(desde, hasta);

        var reqInt = PeticionDeAc($"CN=AC intermedia de prueba {nombre}, O=Pruebas FIRMATH, C=CU", claveIntermedio);
        reqInt.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Raiz, true, false));
        using var intSinClave = reqInt.Create(Raiz, desde.AddDays(1), hasta.AddDays(-1), RandomNumberGenerator.GetBytes(8));
        Intermedio = X509CertificateLoader.LoadCertificate(intSinClave.RawData);
    }

    /// <summary>La raíz autofirmada, solo la parte pública.</summary>
    public X509Certificate2 Raiz { get; }

    /// <summary>El intermedio, solo la parte pública.</summary>
    public X509Certificate2 Intermedio { get; }

    /// <summary>
    /// Emite una hoja desde el intermedio y la devuelve como PKCS#12 (con el intermedio dentro si se pide), protegida con
    /// <see cref="CertificadosDePrueba.Contrasena"/>.
    /// </summary>
    public byte[] Hoja(
        TipoClave tipo = TipoClave.Rsa2048,
        string sujeto = "CN=Titular de prueba, O=Pruebas FIRMATH, C=CU",
        X509KeyUsageFlags? uso = X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation,
        DateTimeOffset? desde = null,
        DateTimeOffset? hasta = null,
        bool conIntermedio = true,
        string? urlOcsp = null,
        string? urlCrl = null)
    {
        using var clave = CertificadosDePrueba.CrearClave(tipo);
        var req = CertificadosDePrueba.Peticion(sujeto, clave, tipo);
        if (uso is { } u) req.CertificateExtensions.Add(new X509KeyUsageExtension(u, true));
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        req.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Intermedio, true, false));
        if (urlOcsp is not null) req.CertificateExtensions.Add(new X509AuthorityInformationAccessExtension([urlOcsp], null));
        if (urlCrl is not null) req.CertificateExtensions.Add(CertificateRevocationListBuilder.BuildCrlDistributionPointExtension([urlCrl]));
        var generador = X509SignatureGenerator.CreateForRSA(claveIntermedio, RSASignaturePadding.Pkcs1);
        using var emitido = req.Create(Intermedio.SubjectName, generador,
            desde ?? DateTimeOffset.UtcNow.AddDays(-1), hasta ?? DateTimeOffset.UtcNow.AddYears(1), RandomNumberGenerator.GetBytes(8));
        using var conClave = CertificadosDePrueba.AnadirClave(emitido, clave);
        var coleccion = new X509Certificate2Collection { conClave };
        if (conIntermedio) coleccion.Add(Intermedio);
        return coleccion.Export(X509ContentType.Pfx, CertificadosDePrueba.Contrasena)!;
    }

    /// <summary>Una TSA local cuyo certificado emite el intermedio: su cadena termina en la raíz de esta PKI.</summary>
    public TsaDePrueba Tsa() => new(Intermedio, claveIntermedio);

    /// <summary>
    /// Lo que respondería el OCSP del intermedio a <paramref name="peticionDer"/> (OCSPRequest, DER): una respuesta
    /// firmada por el intermedio con <paramref name="estado"/> para cada certificado pedido. Con
    /// <paramref name="firmaAjena"/>, la firma es de otra clave (una respuesta falsificada).
    /// </summary>
    public byte[] RespuestaOcsp(byte[] peticionDer, EstadoOcsp estado, DateTimeOffset? emitida = null, DateTimeOffset? siguiente = null, bool firmaAjena = false)
    {
        using var otra = RSA.Create(2048);
        var clave = DotNetUtilities.GetRsaKeyPair(firmaAjena ? otra : claveIntermedio);
        var acBc = new X509CertificateParser().ReadCertificate(Intermedio.RawData);
        var desde = (emitida ?? DateTimeOffset.UtcNow.AddMinutes(-5)).UtcDateTime;
        var hasta = (siguiente ?? DateTimeOffset.UtcNow.AddDays(1)).UtcDateTime;
        var basica = new BasicOcspRespGenerator(clave.Public);
        foreach (var r in new OcspReq(peticionDer).GetRequestList())
        {
            CertificateStatus? estadoBc = estado switch
            {
                EstadoOcsp.Revocado => new RevokedStatus(DateTime.UtcNow.AddDays(-1), CrlReason.KeyCompromise),
                EstadoOcsp.Desconocido => new UnknownStatus(),
                _ => CertificateStatus.Good,
            };
            basica.AddResponse(r.GetCertID(), estadoBc, desde, hasta, null);
        }
        var respuesta = basica.Generate(new Asn1SignatureFactory("SHA256WithRSA", clave.Private), [acBc], DateTime.UtcNow);
        return new OCSPRespGenerator().Generate(OCSPRespGenerator.Successful, respuesta).GetEncoded();
    }

    /// <summary>La CRL del intermedio (DER) con <paramref name="revocados"/>, vigente hasta <paramref name="siguiente"/>.</summary>
    public byte[] Crl(IEnumerable<X509Certificate2> revocados, DateTimeOffset? siguiente = null, bool firmaAjena = false)
    {
        var lista = new CertificateRevocationListBuilder();
        foreach (var c in revocados) lista.AddEntry(c, DateTimeOffset.UtcNow.AddDays(-1), X509RevocationReason.KeyCompromise);
        using var otra = RSA.Create(2048);
        var generador = X509SignatureGenerator.CreateForRSA(firmaAjena ? otra : claveIntermedio, RSASignaturePadding.Pkcs1);
        return lista.Build(Intermedio.SubjectName, generador, System.Numerics.BigInteger.One, (siguiente ?? DateTimeOffset.UtcNow.AddDays(1)),
            HashAlgorithmName.SHA256, X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Intermedio, true, false), DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    public void Dispose()
    {
        Raiz.Dispose();
        Intermedio.Dispose();
        claveRaiz.Dispose();
        claveIntermedio.Dispose();
    }

    private static CertificateRequest PeticionDeAc(string sujeto, RSA clave)
    {
        var req = new CertificateRequest(sujeto, clave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        req.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(req.PublicKey, false));
        return req;
    }
}
