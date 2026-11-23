// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Certificados;
using Firmath.Infrastructure.Certificados;
using Firmath.Pruebas.Comun;

using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;

namespace Firmath.Infrastructure.Tests;

/// <summary>
/// Los .p12 antiguos cifran los certificados con RC2-40, que .NET no admite en Android. El lector los
/// abre igualmente con BouncyCastle. Aquí se simula el fallo de Android, porque en Windows RC2 sí funciona.
/// El .p12 RC2 se genera en la prueba; nunca uno real.
/// </summary>
public sealed class LectorPkcs12Rc2Tests
{
    private const string Contrasena = CertificadosDePrueba.Contrasena;

    // Así falla la lectura nativa en Android con un .p12 RC2: no distingue el algoritmo de la contraseña.
    private static X509Certificate2Collection ComoEnAndroid(byte[] pkcs12, string contrasena, X509KeyStorageFlags banderas)
        => throw new CryptographicException("The certificate data cannot be read with the provided password, the password may be incorrect.");

    [Fact]
    public void El_p12_de_prueba_esta_cifrado_con_RC2()
    {
        var oidRc2_40 = PkcsObjectIdentifiers.PbewithShaAnd40BitRC2Cbc.GetEncoded();

        Assert.True(Contiene(Pkcs12Rc2(), oidRc2_40[2..]));
    }

    [Fact]
    public void Si_la_lectura_nativa_no_abre_un_p12_RC2_se_abre_con_BouncyCastle_y_la_clave_firma()
    {
        var lector = new LectorPkcs12(ComoEnAndroid);

        var lectura = lector.Leer(Pkcs12Rc2(), Contrasena);

        Assert.Null(lectura.Error);
        using var certificado = lectura.Certificado!;
        Assert.Equal("Titular RC2", certificado.Certificado.GetNameInfo(X509NameType.SimpleName, forIssuer: false));
        using var rsa = certificado.Certificado.GetRSAPrivateKey()!;
        byte[] datos = [1, 2, 3];
        var firma = rsa.SignData(datos, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var publica = certificado.Certificado.GetRSAPublicKey()!;
        Assert.True(publica.VerifyData(datos, firma, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }

    [Fact]
    public void Con_la_contrasena_equivocada_el_p12_RC2_sigue_dando_contrasena_incorrecta()
    {
        var lector = new LectorPkcs12(ComoEnAndroid);

        var lectura = lector.Leer(Pkcs12Rc2(), "equivocada");

        Assert.Null(lectura.Certificado);
        Assert.Equal(ErrorDeCertificado.ContrasenaIncorrecta, lectura.Error);
    }

    [Fact]
    public void Un_archivo_que_no_es_un_p12_sigue_siendo_archivo_no_valido()
    {
        var lector = new LectorPkcs12(static (_, _, _) => throw new CryptographicException("ASN1 corrupted data."));

        var lectura = lector.Leer([0x25, 0x50, 0x44, 0x46, 0x2D], Contrasena);

        Assert.Equal(ErrorDeCertificado.ArchivoNoValido, lectura.Error);
    }

    /// <summary>Un .p12 como los de OpenSSL antiguo: certificados con RC2-40 y clave con 3DES.</summary>
    private static byte[] Pkcs12Rc2()
    {
        var generador = GeneratorUtilities.GetKeyPairGenerator("RSA");
        generador.Init(new KeyGenerationParameters(new SecureRandom(), 2048));
        var par = generador.GenerateKeyPair();

        var nombre = new Org.BouncyCastle.Asn1.X509.X509Name("CN=Titular RC2, O=Pruebas FIRMATH, C=CU");
        var gen = new X509V3CertificateGenerator();
        gen.SetSerialNumber(Org.BouncyCastle.Math.BigInteger.ValueOf(DateTime.UtcNow.Ticks));
        gen.SetIssuerDN(nombre);
        gen.SetSubjectDN(nombre);
        gen.SetNotBefore(DateTime.UtcNow.AddDays(-1));
        gen.SetNotAfter(DateTime.UtcNow.AddYears(1));
        gen.SetPublicKey(par.Public);
        gen.AddExtension(
            Org.BouncyCastle.Asn1.X509.X509Extensions.KeyUsage,
            true,
            new Org.BouncyCastle.Asn1.X509.KeyUsage(Org.BouncyCastle.Asn1.X509.KeyUsage.DigitalSignature | Org.BouncyCastle.Asn1.X509.KeyUsage.NonRepudiation));
        var cert = gen.Generate(new Org.BouncyCastle.Crypto.Operators.Asn1SignatureFactory("SHA256WITHRSA", par.Private));

        var almacen = new Pkcs12StoreBuilder()
            .SetCertAlgorithm(PkcsObjectIdentifiers.PbewithShaAnd40BitRC2Cbc)
            .SetKeyAlgorithm(PkcsObjectIdentifiers.PbeWithShaAnd3KeyTripleDesCbc)
            .Build();
        var entrada = new X509CertificateEntry(cert);
        almacen.SetKeyEntry("titular", new AsymmetricKeyEntry(par.Private), [entrada]);
        using var ms = new MemoryStream();
        almacen.Save(ms, Contrasena.ToCharArray(), new SecureRandom());
        return ms.ToArray();
    }

    private static bool Contiene(byte[] datos, byte[] patron) => datos.AsSpan().IndexOf(patron) >= 0;
}
