using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Firmath.Pruebas.Comun;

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
        bool conIntermedio = true)
    {
        using var clave = CertificadosDePrueba.CrearClave(tipo);
        var req = CertificadosDePrueba.Peticion(sujeto, clave, tipo);
        if (uso is { } u) req.CertificateExtensions.Add(new X509KeyUsageExtension(u, true));
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        req.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(Intermedio, true, false));
        var generador = X509SignatureGenerator.CreateForRSA(claveIntermedio, RSASignaturePadding.Pkcs1);
        using var emitido = req.Create(Intermedio.SubjectName, generador,
            desde ?? DateTimeOffset.UtcNow.AddDays(-1), hasta ?? DateTimeOffset.UtcNow.AddYears(1), RandomNumberGenerator.GetBytes(8));
        using var conClave = CertificadosDePrueba.AnadirClave(emitido, clave);
        var coleccion = new X509Certificate2Collection { conClave };
        if (conIntermedio) coleccion.Add(Intermedio);
        return coleccion.Export(X509ContentType.Pfx, CertificadosDePrueba.Contrasena)!;
    }

    /// <summary>Una TSA local cuyo certificado emite el intermedio: su cadena termina en la raíz de esta PKI.</summary>
    public TsaDePrueba Tsa(bool conUsoDeSellado = true) => new(Intermedio, claveIntermedio, conUsoDeSellado);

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
