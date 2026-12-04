using System.Security.Cryptography.X509Certificates;
using Firmath.Pruebas.Comun;
using Firmath.UiAcceptance.Tools;

namespace Firmath.UiAcceptance.Tools.Tests;

/// <summary>Datos de la prueba de aceptación: PDF neutros y un certificado de prueba, nunca datos reales.</summary>
public sealed class MakeTestDataCommandTests : IDisposable
{
    // Con un espacio, como «Expediente para Registro»: las rutas con espacios tienen que funcionar.
    private readonly string carpeta = Path.Combine(Path.GetTempPath(), "firmath uit " + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(carpeta)) Directory.Delete(carpeta, recursive: true);
    }

    [Fact]
    public void Run_CreaElPdfSinFirmarElCertificadoYLosPdfFirmados()
    {
        var codigo = MakeTestDataCommand.Run(carpeta, TextWriter.Null);

        Assert.Equal(0, codigo);
        foreach (var nombre in new[] { MakeTestDataCommand.UnsignedPdf, MakeTestDataCommand.TestCertificate,
                     MakeTestDataCommand.SignedPdf, MakeTestDataCommand.ModifiedPdf })
        {
            Assert.True(File.Exists(Path.Combine(carpeta, nombre)), nombre);
        }
        Assert.Empty(VerificadorIndependiente.Verificar(File.ReadAllBytes(Path.Combine(carpeta, MakeTestDataCommand.UnsignedPdf))));
    }

    [Fact]
    public void Run_ElPdfSinFirmarLlevaElTextoDelContratoDeEjemplo()
    {
        MakeTestDataCommand.Run(carpeta, TextWriter.Null);

        using var doc = MiPdf.PdfDocument.Open(Path.Combine(carpeta, MakeTestDataCommand.UnsignedPdf));
        var texto = doc.GetPage(1).ExtractText();
        Assert.Contains("CONTRATO DE EJEMPLO", texto);
        Assert.Contains("No tiene valor legal", texto);
    }

    [Fact]
    public void Run_ElPdfFirmadoTieneUnaFirmaIntegraQueCubreTodo()
    {
        MakeTestDataCommand.Run(carpeta, TextWriter.Null);

        var firma = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(Path.Combine(carpeta, MakeTestDataCommand.SignedPdf))));
        Assert.True(firma.Integra);
        Assert.True(firma.CubreTodo);
    }

    [Fact]
    public void Run_ElPdfModificadoConservaLaFirmaPeroYaNoCubreTodo()
    {
        MakeTestDataCommand.Run(carpeta, TextWriter.Null);

        var firma = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(Path.Combine(carpeta, MakeTestDataCommand.ModifiedPdf))));
        Assert.True(firma.Integra);
        Assert.False(firma.CubreTodo);
    }

    [Fact]
    public void Run_ElPdfModificadoCambiaDeVerdadElContenidoDeLaPagina()
    {
        MakeTestDataCommand.Run(carpeta, TextWriter.Null);

        using var doc = MiPdf.PdfDocument.Open(Path.Combine(carpeta, MakeTestDataCommand.ModifiedPdf));
        Assert.Contains("CAMBIO DESPUES DE FIRMAR", doc.GetPage(1).ExtractText());
    }

    [Fact]
    public void Run_ElCertificadoSeAbreConLaContrasenaDePruebaYEsDePrueba()
    {
        MakeTestDataCommand.Run(carpeta, TextWriter.Null);

        using var cert = X509CertificateLoader.LoadPkcs12FromFile(
            Path.Combine(carpeta, MakeTestDataCommand.TestCertificate), MakeTestDataCommand.TestPassword);
        Assert.True(cert.HasPrivateKey);
        Assert.Contains("prueba", cert.Subject, StringComparison.OrdinalIgnoreCase);
    }
}
