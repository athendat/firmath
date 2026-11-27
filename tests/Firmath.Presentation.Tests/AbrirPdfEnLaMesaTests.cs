// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 de "Abrir un PDF": los errores al abrir se muestran en la Mesa con su frase y su salida, y la
/// contraseña del PDF llega a Confirmar. Con el motor PDF real y los PDF generados en cada prueba.
/// </summary>
public sealed class AbrirPdfEnLaMesaTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private string Cifrado(string nombre = "Protegido.pdf")
    {
        var ruta = _e.Entorno.Ruta(nombre);
        Fixtures.Cifrar(_e.Entorno.Pdf("Base.pdf"), ruta, AlgoritmoDeCifrado.Aes256);
        return ruta;
    }

    [Fact]
    public async Task Un_PDF_protegido_se_explica_en_la_Mesa_con_su_salida_y_no_navega()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();

        await _e.Mesa.AbrirPdfAsync(Cifrado());

        Assert.True(_e.Mesa.HayError);
        Assert.Equal("PDF protegido", _e.Mesa.ErrorPalabra);
        Assert.Equal(GravedadDeError.Aviso, _e.Mesa.ErrorGravedad);
        Assert.Equal("Este PDF tiene contraseña de apertura. Escríbela para poder firmarlo.", _e.Mesa.ErrorFrase);
        Assert.Equal("Escribir contraseña del PDF", _e.Mesa.ErrorSalida);
        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task La_salida_de_PDF_protegido_muestra_el_campo_de_contrasena_en_la_Mesa()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        await _e.Mesa.AbrirPdfAsync(Cifrado());

        await _e.Mesa.SalidaCommand.ExecuteAsync(null);

        Assert.True(_e.Mesa.PideContrasenaPdf);
        Assert.False(_e.Mesa.HayError);
        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Una_contrasena_incorrecta_se_explica_en_la_Mesa_con_la_misma_salida()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        await _e.Mesa.AbrirPdfAsync(Cifrado());
        await _e.Mesa.SalidaCommand.ExecuteAsync(null);
        _e.Mesa.ContrasenaPdf = "equivocada";

        await _e.Mesa.AbrirConContrasenaCommand.ExecuteAsync(null);

        Assert.Equal("Contraseña incorrecta", _e.Mesa.ErrorPalabra);
        Assert.Equal("Esa contraseña no abre el PDF. Prueba otra vez.", _e.Mesa.ErrorFrase);
        Assert.Equal("Escribir contraseña del PDF", _e.Mesa.ErrorSalida);
        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Con_la_contrasena_correcta_va_a_Confirmar_que_la_recibe_y_el_PDF_cifrado_se_firma()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        var pdf = Cifrado();
        var antes = File.ReadAllBytes(pdf);
        await _e.Mesa.AbrirPdfAsync(pdf);
        await _e.Mesa.SalidaCommand.ExecuteAsync(null);
        _e.Mesa.ContrasenaPdf = Fixtures.ContrasenaDeUsuario;

        await _e.Mesa.AbrirConContrasenaCommand.ExecuteAsync(null);

        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        Assert.True(confirmar.PideContrasenaPdf);
        Assert.Equal(Fixtures.ContrasenaDeUsuario, confirmar.ContrasenaPdf);
        Assert.False(_e.Mesa.HayError);

        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);

        Assert.IsType<Firmado.FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal(antes, File.ReadAllBytes(pdf));
        Assert.True(File.Exists(Path.Combine(_e.Carpeta, "Protegido_firmado.pdf")));
    }

    /// <summary>Como un PDF impreso desde Chrome: el motor repara la xref, pero no tiene firmas y se firma.</summary>
    [Fact]
    public async Task Un_PDF_reparado_sin_firmas_se_abre_sin_error_y_se_firma()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        var pdf = _e.Entorno.PdfConObjetoInexistente("Impreso.pdf");
        var antes = File.ReadAllBytes(pdf);

        await _e.Mesa.AbrirPdfAsync(pdf);

        Assert.False(_e.Mesa.HayError);
        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        Assert.IsType<Firmado.FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal(antes, File.ReadAllBytes(pdf));
        var ind = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(Path.Combine(_e.Carpeta, "Impreso_firmado.pdf"))));
        Assert.True(ind.Integra, ind.Error);
    }

    [Fact]
    public async Task Sin_certificado_la_contrasena_del_PDF_sigue_por_Importar_hasta_Confirmar()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Mesa.AbrirPdfAsync(Cifrado());
        await _e.Mesa.SalidaCommand.ExecuteAsync(null);
        _e.Mesa.ContrasenaPdf = Fixtures.ContrasenaDeUsuario;

        await _e.Mesa.AbrirConContrasenaCommand.ExecuteAsync(null);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        _e.Picker.Certificado = _e.Certificado();
        await importar.ElegirArchivoCommand.ExecuteAsync(null);
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);

        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        Assert.Equal(Fixtures.ContrasenaDeUsuario, confirmar.ContrasenaPdf);
    }

    [Fact]
    public async Task Un_PDF_danado_se_explica_en_la_Mesa_con_la_salida_Elegir_otro_PDF()
    {
        // Truncado y ya firmado: un PDF reparado con firmas es «PDF dañado» (uno sin firmas se abre, ADR 0003).
        var firmado = _e.Entorno.Ruta("Firmado.pdf");
        using (var certificado = CertificadosDePrueba.Cargar(CertificadosDePrueba.Pkcs12()))
            Fixtures.FirmarPkcs7(_e.Entorno.Pdf("Sano.pdf"), firmado, certificado, DateTimeOffset.UtcNow);
        var truncado = _e.Entorno.Ruta("Truncado.pdf");
        File.WriteAllBytes(truncado, File.ReadAllBytes(firmado)[..^40]);
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();

        await _e.Mesa.AbrirPdfAsync(truncado);

        Assert.Equal("PDF dañado", _e.Mesa.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, _e.Mesa.ErrorGravedad);
        Assert.Equal("No pudimos leer este archivo. Pide una copia nueva a quien te lo envió.", _e.Mesa.ErrorFrase);
        Assert.Equal("Elegir otro PDF", _e.Mesa.ErrorSalida);
        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Un_archivo_que_no_es_PDF_se_explica_en_la_Mesa_con_la_salida_Elegir_otro_PDF()
    {
        var texto = _e.Entorno.Ruta("Notas.pdf");
        File.WriteAllText(texto, "esto no es un PDF");
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();

        await _e.Mesa.AbrirPdfAsync(texto);

        Assert.Equal("Archivo no válido", _e.Mesa.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, _e.Mesa.ErrorGravedad);
        Assert.Equal("Conviértelo a PDF y ábrelo aquí", _e.Mesa.ErrorFrase);
        Assert.Equal("Elegir otro PDF", _e.Mesa.ErrorSalida);
        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Elegir_otro_PDF_tras_un_error_abre_el_elegido_y_limpia_el_error()
    {
        var texto = _e.Entorno.Ruta("Notas.pdf");
        File.WriteAllText(texto, "esto no es un PDF");
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        await _e.Mesa.AbrirPdfAsync(texto);
        _e.Picker.Pdf = _e.Entorno.Pdf("Bueno.pdf");

        await _e.Mesa.SalidaCommand.ExecuteAsync(null);

        Assert.False(_e.Mesa.HayError);
        Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Un_error_al_firmar_desde_Verificar_se_muestra_en_la_Mesa()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        await _e.Navegacion.NavigateTo<Verificar.VerificarViewModel>(Cifrado());
        var verificar = Assert.IsType<Verificar.VerificarViewModel>(_e.Navegacion.Visible);

        await verificar.FirmarEsteCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.Equal("PDF protegido", _e.Mesa.ErrorPalabra);
    }
}
