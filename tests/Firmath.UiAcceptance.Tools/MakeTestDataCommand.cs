// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Pruebas.Comun;

using MiPdf;
using MiPdf.Fonts;
using MiPdf.IO;

namespace Firmath.UiAcceptance.Tools;

/// <summary>
/// Genera los datos de la prueba de aceptación de la interfaz: un PDF neutro sin firmar, un certificado de prueba
/// (de una PKI de prueba, nunca real) y dos PDF firmados con él, uno intacto y otro modificado después de firmar.
/// Los datos salen también en las capturas de los manuales, así que no llevan datos personales.
/// </summary>
public static class MakeTestDataCommand
{
    public const string UnsignedPdf = "contrato-de-ejemplo.pdf";
    public const string TestCertificate = "certificado-de-prueba.p12";
    public const string SignedPdf = "contrato-firmado.pdf";
    public const string ModifiedPdf = "contrato-modificado-tras-firmar.pdf";

    /// <summary>Contraseña del certificado de prueba.</summary>
    public const string TestPassword = CertificadosDePrueba.Contrasena;

    /// <summary>Titular del certificado de prueba, tal como lo mostrará la app.</summary>
    public const string TestSubject = "CN=Ana Pérez (certificado de prueba), O=Pruebas FIRMATH, C=CU";

    /// <summary>Escribe los cuatro ficheros en <paramref name="folder"/> (la crea si falta). Devuelve 0.</summary>
    public static int Run(string folder, TextWriter output)
    {
        Directory.CreateDirectory(folder);
        var sinFirmar = Path.Combine(folder, UnsignedPdf);
        WriteSampleContract(sinFirmar);

        using var pki = new PkiDePrueba("FIRMATH");
        var p12 = pki.Hoja(sujeto: TestSubject);
        File.WriteAllBytes(Path.Combine(folder, TestCertificate), p12);

        using var certificado = CertificadosDePrueba.Cargar(p12);
        var firmado = Path.Combine(folder, SignedPdf);
        Fixtures.FirmarPkcs7(sinFirmar, firmado, certificado, DateTimeOffset.Now, [pki.Intermedio]);
        Fixtures.CambiarContenidoDePagina(firmado, Path.Combine(folder, ModifiedPdf));

        foreach (var nombre in new[] { UnsignedPdf, TestCertificate, SignedPdf, ModifiedPdf })
        {
            output.WriteLine(Path.Combine(folder, nombre));
        }
        return 0;
    }

    /// <summary>Un contrato de ejemplo de dos páginas con texto neutro.</summary>
    private static void WriteSampleContract(string path)
    {
        var temporal = path + ".tmp";
        File.WriteAllBytes(temporal, Entorno.PdfMinimo(paginas: 2));
        try
        {
            using (var doc = PdfDocument.Open(temporal))
            {
                // El lienzo escribe lo dibujado al cerrarse (Dispose): sin using, la página queda igual.
                using (var lienzo = doc.GetPage(1).GetCanvas())
                {
                    lienzo.DrawText("CONTRATO DE EJEMPLO", PdfStandardFont.HelveticaBold, 18, 72, 720);
                    lienzo.DrawText("Documento de prueba para FIRMATH. No tiene valor legal.", PdfStandardFont.Helvetica, 11, 72, 690);
                    lienzo.DrawText("Primera. Las partes acuerdan revisar este documento.", PdfStandardFont.Helvetica, 11, 72, 660);
                    lienzo.DrawText("Segunda. La firma digital se coloca al pie de la pagina.", PdfStandardFont.Helvetica, 11, 72, 640);
                }
                using (var lienzo = doc.GetPage(2).GetCanvas())
                {
                    lienzo.DrawText("Pagina 2 de 2", PdfStandardFont.Helvetica, 11, 72, 720);
                }
                doc.Save(path);
            }
        }
        finally
        {
            File.Delete(temporal);
        }
    }
}
