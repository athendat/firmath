// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Certificados;

using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Pkcs;

namespace Firmath.Infrastructure.Certificados;

/// <summary>
/// Lectura de PKCS#12 con <see cref="X509CertificateLoader"/>. La clave privada vive solo en memoria:
/// <c>EphemeralKeySet</c> en Windows; en Android y Linux no existe y <c>DefaultKeySet</c> tampoco la persiste.
/// Si la lectura nativa falla, se intenta con BouncyCastle: .NET no admite RC2 en Android y muchos .p12 antiguos
/// cifran los certificados con RC2-40.
/// </summary>
public sealed class LectorPkcs12 : ILectorPkcs12
{
    private readonly Func<byte[], string, X509KeyStorageFlags, X509Certificate2Collection> _cargaNativa;

    public LectorPkcs12()
        : this(static (datos, contrasena, banderas) => X509CertificateLoader.LoadPkcs12Collection(datos, contrasena, banderas))
    {
    }

    /// <param name="cargaNativa">La lectura de .NET; las pruebas la sustituyen para simular Android.</param>
    internal LectorPkcs12(Func<byte[], string, X509KeyStorageFlags, X509Certificate2Collection> cargaNativa)
    {
        _cargaNativa = cargaNativa;
    }

    private static X509KeyStorageFlags Banderas =>
        OperatingSystem.IsWindows() ? X509KeyStorageFlags.EphemeralKeySet : X509KeyStorageFlags.DefaultKeySet;

    public LecturaPkcs12 Leer(byte[] pkcs12, string contrasena)
    {
        ArgumentNullException.ThrowIfNull(pkcs12);
        X509Certificate2Collection coleccion;
        try
        {
            coleccion = _cargaNativa(pkcs12, contrasena, Banderas);
        }
        catch (CryptographicException ex)
        {
            // En Android, un .p12 RC2 falla como si la contraseña fuera incorrecta: BouncyCastle decide.
            if (ConBouncyCastle(pkcs12, contrasena) is { } alternativa)
            {
                coleccion = alternativa;
            }
            else
            {
                return new(null, EsContrasenaIncorrecta(ex) ? ErrorDeCertificado.ContrasenaIncorrecta : ErrorDeCertificado.ArchivoNoValido);
            }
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

    /// <summary>
    /// Lee el PKCS#12 con BouncyCastle (código gestionado, admite RC2) y pasa la clave a .NET en memoria.
    /// Devuelve <see langword="null"/> si tampoco así se puede leer.
    /// </summary>
    private static X509Certificate2Collection? ConBouncyCastle(byte[] pkcs12, string contrasena)
    {
        Pkcs12Store almacen;
        try
        {
            almacen = new Pkcs12StoreBuilder().Build();
            using var flujo = new MemoryStream(pkcs12, writable: false);
            almacen.Load(flujo, contrasena.ToCharArray());
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException
            or Org.BouncyCastle.Security.SecurityUtilityException or CryptoException or InvalidCastException)
        {
            return null;
        }

        var coleccion = new X509Certificate2Collection();
        foreach (var alias in almacen.Aliases)
        {
            var cadena = almacen.GetCertificateChain(alias);
            if (!almacen.IsKeyEntry(alias) || cadena is not { Length: > 0 }) continue;

            var clave = almacen.GetKey(alias).Key;
            using var publico = X509CertificateLoader.LoadCertificate(cadena[0].Certificate.GetEncoded());
            coleccion.Add(ConClave(publico, PrivateKeyInfoFactory.CreatePrivateKeyInfo(clave).GetDerEncoded(), clave));
            foreach (var resto in cadena.Skip(1))
                coleccion.Add(X509CertificateLoader.LoadCertificate(resto.Certificate.GetEncoded()));
        }
        foreach (var alias in almacen.Aliases.Where(a => almacen.IsCertificateEntry(a)))
            coleccion.Add(X509CertificateLoader.LoadCertificate(almacen.GetCertificate(alias).Certificate.GetEncoded()));

        return coleccion.Count > 0 ? coleccion : null;
    }

    private static X509Certificate2 ConClave(X509Certificate2 publico, byte[] pkcs8, AsymmetricKeyParameter clave)
    {
        try
        {
            if (clave is ECPrivateKeyParameters)
            {
                using var ec = ECDsa.Create();
                ec.ImportPkcs8PrivateKey(pkcs8, out _);
                return publico.CopyWithPrivateKey(ec);
            }

            using var rsa = RSA.Create();
            rsa.ImportPkcs8PrivateKey(pkcs8, out _);
            return publico.CopyWithPrivateKey(rsa);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(pkcs8);
        }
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
