using MiPdf.Signatures;

namespace Firmath.Pruebas.Comun;

/// <summary>
/// PDF de partida que solo se pueden fabricar con una biblioteca PDF (aquí miPDFlib). Sirven de entrada para
/// cualquier motor: el motor bajo prueba nunca los genera.
/// </summary>
public static class Fixtures
{
    /// <summary>Certifica el PDF con DocMDP P=1 (no admite más cambios) usando un certificado autofirmado.</summary>
    public static void CertificarSinCambios(string origen, string destino) => Certificar(origen, destino, CertificationLevel.NoChanges);

    /// <summary>Certifica el PDF con DocMDP P=2 (admite rellenar formularios y firmar).</summary>
    public static void CertificarRellenarFormularios(string origen, string destino) => Certificar(origen, destino, CertificationLevel.FormFilling);

    private static void Certificar(string origen, string destino, CertificationLevel nivel)
    {
        using var c = CertificadosDePrueba.Cargar(CertificadosDePrueba.Pkcs12(sujeto: "CN=Certificador de prueba, O=Pruebas FIRMATH, C=CU"));
        PdfSigner.SignFile(origen, destino, c, new PdfSignatureOptions { Certification = nivel });
    }
}
