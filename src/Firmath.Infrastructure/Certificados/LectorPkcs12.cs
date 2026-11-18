using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Certificados;

namespace Firmath.Infrastructure.Certificados;

/// <summary>
/// Lectura de PKCS#12 con <see cref="X509CertificateLoader"/>. La clave privada vive solo en memoria:
/// <c>EphemeralKeySet</c> en Windows; en Android y Linux no existe y <c>DefaultKeySet</c> tampoco la persiste.
/// </summary>
public sealed class LectorPkcs12 : ILectorPkcs12
{
    private static X509KeyStorageFlags Banderas =>
        OperatingSystem.IsWindows() ? X509KeyStorageFlags.EphemeralKeySet : X509KeyStorageFlags.DefaultKeySet;

    public LecturaPkcs12 Leer(byte[] pkcs12, string contrasena)
    {
        ArgumentNullException.ThrowIfNull(pkcs12);
        X509Certificate2Collection coleccion;
        try
        {
            coleccion = X509CertificateLoader.LoadPkcs12Collection(pkcs12, contrasena, Banderas);
        }
        catch (CryptographicException ex)
        {
            return new(null, EsContrasenaIncorrecta(ex) ? ErrorDeCertificado.ContrasenaIncorrecta : ErrorDeCertificado.ArchivoNoValido);
        }

        var conClave = coleccion.FirstOrDefault(c => c.HasPrivateKey && TieneClaveUsable(c));
        if (conClave is null)
        {
            foreach (var c in coleccion) c.Dispose();
            return new(null, ErrorDeCertificado.ArchivoNoValido);
        }
        var resto = coleccion.Where(c => !ReferenceEquals(c, conClave)).ToList();
        return new(new CertificadoAbierto(conClave, resto), null);
    }

    private static bool TieneClaveUsable(X509Certificate2 c)
    {
        using var rsa = c.GetRSAPublicKey();
        using var ec = c.GetECDsaPublicKey();
        return rsa is not null || ec is not null;
    }

    // Windows informa ERROR_INVALID_PASSWORD (0x80070056); otras plataformas, en el mensaje.
    private static bool EsContrasenaIncorrecta(CryptographicException ex) =>
        ex.HResult == unchecked((int)0x80070056)
        || ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("contraseña", StringComparison.OrdinalIgnoreCase);
}
