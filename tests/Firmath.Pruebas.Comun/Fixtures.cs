// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

using MiPdf;
using MiPdf.Fonts;
using MiPdf.IO;
using MiPdf.Security;
using MiPdf.Signatures;

namespace Firmath.Pruebas.Comun;

public enum AlgoritmoDeCifrado { Aes256, Aes128, Rc4 }

/// <summary>
/// PDF de partida que solo se pueden fabricar con una biblioteca PDF (aquí miPDFlib). Sirven de entrada para
/// cualquier motor: el motor bajo prueba nunca los genera.
/// </summary>
public static class Fixtures
{
    public const string ContrasenaDeUsuario = "abrir-de-prueba";
    public const string ContrasenaDePropietario = "propietario-de-prueba";

    /// <summary>Contraseña de usuario del PDF de terceros (<see cref="ThirdPartyEncryptedPdf"/>).</summary>
    public const string ThirdPartyUserPassword = "1234";

    /// <summary>
    /// PDF cifrado con AES-256 por una herramienta ajena a miPDFlib (PyMuPDF/MuPDF, generado una vez con
    /// <c>Assets/generate_mupdf_aes256.py</c>). Tiene una página con texto y un rectángulo azul relleno.
    /// </summary>
    public static string ThirdPartyEncryptedPdf => Path.Combine(AppContext.BaseDirectory, "Assets", "mupdf-aes256.pdf");

    /// <summary>Certifica el PDF con DocMDP P=1 (no admite más cambios) usando un certificado autofirmado.</summary>
    public static void CertificarSinCambios(string origen, string destino) => Certificar(origen, destino, CertificationLevel.NoChanges);

    /// <summary>Certifica el PDF con DocMDP P=2 (admite rellenar formularios y firmar).</summary>
    public static void CertificarRellenarFormularios(string origen, string destino) => Certificar(origen, destino, CertificationLevel.FormFilling);

    /// <summary>Cifra el PDF con contraseña de usuario y de propietario (guardado completo, como exige el cifrado).</summary>
    public static void Cifrar(string origen, string destino, AlgoritmoDeCifrado algoritmo)
    {
        using var d = PdfDocument.Open(File.ReadAllBytes(origen));
        d.Encrypt(new PdfEncryptionOptions
        {
            UserPassword = ContrasenaDeUsuario,
            OwnerPassword = ContrasenaDePropietario,
            Algorithm = algoritmo switch
            {
                AlgoritmoDeCifrado.Aes128 => PdfEncryptionAlgorithm.Aes128,
                AlgoritmoDeCifrado.Rc4 => PdfEncryptionAlgorithm.Rc4_128,
                _ => PdfEncryptionAlgorithm.Aes256,
            },
            Permissions = PdfPermissions.Print,
        });
        d.Save(destino);
    }

    /// <summary>Añade una revisión con un /DSS (datos de validación con los certificados de las firmas).</summary>
    public static void AnadirDss(string origen, string destino, string? contrasena = null) =>
        File.WriteAllBytes(destino, PdfLtv.AddValidationData(File.ReadAllBytes(origen),
            new LtvOptions { RevocationSource = new SinRevocacion(), Password = contrasena }).Pdf);

    /// <summary>Añade una revisión con un sello de tiempo de documento (/SubFilter /ETSI.RFC3161).</summary>
    public static void AnadirSelloDeDocumento(string origen, string destino, TsaDePrueba tsa) =>
        File.WriteAllBytes(destino, PdfSigner.AddDocumentTimestamp(File.ReadAllBytes(origen), tsa));

    /// <summary>Añade una revisión incremental que dibuja texto nuevo en la página 1.</summary>
    public static void CambiarContenidoDePagina(string origen, string destino)
    {
        using var doc = PdfDocument.Open(origen);
        doc.GetPage(1).GetCanvas().DrawText("CAMBIO DESPUES DE FIRMAR", PdfStandardFont.Helvetica, 20, 72, 300);
        doc.Save(destino, new PdfSaveOptions { Incremental = true });
    }

    /// <summary>
    /// Firma como lo haría otra herramienta (p. ej. XETID): <c>adbe.pkcs7.detached</c> con signing-time, y el CMS hecho
    /// con .NET. El certificado debe traer la clave privada.
    /// </summary>
    public static void FirmarPkcs7(string origen, string destino, X509Certificate2 certificado, DateTimeOffset horaFirmada,
                                   IEnumerable<X509Certificate2>? intermedios = null)
    {
        var opciones = new PdfSignatureOptions { Format = PdfSignatureFormat.Pkcs7Detached, FieldName = "XETID1", SigningTime = horaFirmada };
        var prep = PdfSigner.PrepareExternalSignature(File.ReadAllBytes(origen), opciones, certificado, 16384);
        var cms = new SignedCms(new ContentInfo(prep.GetSignedData()), detached: true);
        var firmante = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, certificado)
        {
            DigestAlgorithm = new Oid(VerificadorIndependiente.OidSha256),
            IncludeOption = X509IncludeOption.EndCertOnly,
        };
        foreach (var i in intermedios ?? []) firmante.Certificates.Add(i);
        firmante.SignedAttributes.Add(new Pkcs9SigningTime(horaFirmada.UtcDateTime));
        cms.ComputeSignature(firmante, silent: true);
        File.WriteAllBytes(destino, PdfSigner.CompleteExternalSignature(prep, cms.Encode()));
    }

    private static void Certificar(string origen, string destino, CertificationLevel nivel)
    {
        using var c = CertificadosDePrueba.Cargar(CertificadosDePrueba.Pkcs12(sujeto: "CN=Certificador de prueba, O=Pruebas FIRMATH, C=CU"));
        PdfSigner.SignFile(origen, destino, c, new PdfSignatureOptions { Certification = nivel });
    }

    /// <summary>Fuente de revocación sin red: solo sirve para que el /DSS lleve los certificados.</summary>
    private sealed class SinRevocacion : IRevocationSource
    {
        public IReadOnlyList<X509Certificate2> GetIssuers(X509Certificate2 certificate) => [];

        public byte[]? GetOcspResponse(X509Certificate2 certificate, X509Certificate2 issuer) => null;

        public IReadOnlyList<byte[]> GetCrls(X509Certificate2 certificate) => [];
    }
}
