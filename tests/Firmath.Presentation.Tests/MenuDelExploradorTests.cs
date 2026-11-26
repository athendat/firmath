// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3: «Firmar con FIRMATH» en el menú del Explorador abre la app directamente en Colocar con ese PDF, con la app
/// cerrada o ya abierta, y pasando antes por la primera vez si hace falta.
/// </summary>
public sealed class MenuDelExploradorTests : IDisposable
{
    private readonly ExploradorSimulado _explorador = new();
    private readonly Escenario _e;

    public MenuDelExploradorTests()
    {
        _e = Nuevo(primeraVez: false);
    }

    private Escenario Nuevo(bool primeraVez) =>
        new(plataforma: s => s.AddSingleton<IShellIntegration>(_explorador), primeraVez: primeraVez);

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Activar_la_app_con_un_PDF_abre_Colocar_con_ese_documento()
    {
        await _e.ElegirCertificadoAsync();
        var pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _explorador.FirmarConFirmathAsync(pdf);

        await _e.Crear<Arranque>().IniciarAsync();

        var colocar = Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Contrato.pdf", colocar.NombreDelDocumento);
        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Con_la_app_abierta_a_mitad_de_otra_firma_el_PDF_nuevo_se_abre_en_Colocar()
    {
        await _e.ElegirCertificadoAsync();
        await _e.Crear<Arranque>().IniciarAsync();
        await _e.Mesa.AbrirPdfAsync(_e.Entorno.Pdf("Anterior.pdf"));
        await _e.SeguirSinFirmaVisibleAsync();

        await _explorador.FirmarConFirmathAsync(_e.Entorno.Pdf("Factura.pdf"));

        var colocar = Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Factura.pdf", colocar.NombreDelDocumento);
        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task La_primera_vez_se_pasa_por_Bienvenida_Importar_y_Crear_mi_firma_y_se_sigue_en_Colocar_con_el_PDF()
    {
        using var e = Nuevo(primeraVez: true);
        await _explorador.FirmarConFirmathAsync(e.Entorno.Pdf("Contrato.pdf"));
        await e.Crear<Arranque>().IniciarAsync();

        var bienvenida = Assert.IsType<BienvenidaViewModel>(e.Navegacion.Visible);
        await bienvenida.EmpezarCommand.ExecuteAsync(null);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        await importar.AbrirArchivoAsync(e.Certificado());
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        var crear = Assert.IsType<CrearFirmaViewModel>(e.Navegacion.Visible);
        Assert.Equal("Configuración inicial · 2 de 2", crear.Etapa);
        crear.IniciarTrazo(10, 20);
        crear.AgregarPunto(30, 40);
        await crear.TerminarTrazoAsync();
        await crear.GuardarCommand.ExecuteAsync(null);

        var colocar = Assert.IsType<ColocarViewModel>(e.Navegacion.Visible);
        Assert.Equal("Contrato.pdf", colocar.NombreDelDocumento);
        Assert.True(colocar.HayApariencia);
        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel)], e.Navegacion.Pila);
    }

    [Fact]
    public async Task Con_certificado_recordado_pero_sin_apariencia_se_crea_la_firma_y_se_sigue_en_Colocar()
    {
        using var e = Nuevo(primeraVez: true);
        await e.Navegacion.IniciarAsync();
        await e.ElegirCertificadoAsync();
        await e.Crear<Arranque>().IniciarAsync();
        Assert.IsType<MesaViewModel>(e.Navegacion.Visible);

        await _explorador.FirmarConFirmathAsync(e.Entorno.Pdf("Contrato.pdf"));

        var crear = Assert.IsType<CrearFirmaViewModel>(e.Navegacion.Visible);
        crear.IniciarTrazo(10, 20);
        crear.AgregarPunto(30, 40);
        await crear.TerminarTrazoAsync();
        await crear.GuardarCommand.ExecuteAsync(null);
        var colocar = Assert.IsType<ColocarViewModel>(e.Navegacion.Visible);
        Assert.Equal("Contrato.pdf", colocar.NombreDelDocumento);
        Assert.True(colocar.HayApariencia);
    }

    [Fact]
    public async Task Sin_certificado_pero_con_apariencia_se_pide_el_certificado_y_se_sigue_en_Colocar()
    {
        await _e.Crear<Arranque>().IniciarAsync();

        await _explorador.FirmarConFirmathAsync(_e.Entorno.Pdf("Contrato.pdf"));

        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await importar.AbrirArchivoAsync(_e.Certificado());
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        var colocar = Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Contrato.pdf", colocar.NombreDelDocumento);
    }

    [Fact]
    public async Task Un_PDF_danado_desde_el_Explorador_se_explica_en_la_Mesa()
    {
        await _e.ElegirCertificadoAsync();
        await _e.Crear<Arranque>().IniciarAsync();
        var danado = _e.Entorno.Ruta("Roto.pdf");
        File.WriteAllText(danado, "%PDF-1.7 esto no es un PDF");

        await _explorador.FirmarConFirmathAsync(danado);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.True(_e.Mesa.HayError);
    }
}
