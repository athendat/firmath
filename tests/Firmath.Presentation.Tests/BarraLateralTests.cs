// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Presentation.Verificar;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3: la barra lateral de Windows (ADR 0004). Sus cuatro destinos de primer nivel (Firmar, que es la Mesa, Verificar,
/// Mis certificados y Ajustes) reemplazan lo que haya sobre la Mesa en lugar de apilarse, y la barra solo se ve en ellos:
/// no en la configuración inicial ni en el flujo de firma, tampoco al arrancar con un PDF desde el Explorador.
/// </summary>
public sealed class BarraLateralTests : IDisposable
{
    private readonly ExploradorSimulado _explorador = new();
    private readonly Escenario _e;

    public BarraLateralTests()
    {
        _e = Nuevo(primeraVez: false);
    }

    private Escenario Nuevo(bool primeraVez) =>
        new(plataforma: s => s.AddSingleton<IShellIntegration>(_explorador), primeraVez: primeraVez);

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Elegir_un_destino_reemplaza_la_pila_sin_acumular_pantallas_detras()
    {
        await _e.Navegacion.IniciarAsync();

        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Verificar);
        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.MisCertificados);
        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Ajustes);

        Assert.Equal([typeof(MesaViewModel), typeof(AjustesViewModel)], _e.Navegacion.Pila);
        Assert.IsType<AjustesViewModel>(_e.Navegacion.Visible);
        Assert.Equal(2, _e.Navegacion.PantallasRetiradas);
    }

    [Theory]
    [InlineData(DestinoPrincipal.Verificar, typeof(VerificarViewModel))]
    [InlineData(DestinoPrincipal.MisCertificados, typeof(CertificadosViewModel))]
    [InlineData(DestinoPrincipal.Ajustes, typeof(AjustesViewModel))]
    [InlineData(DestinoPrincipal.Firmar, typeof(MesaViewModel))]
    public async Task Cada_destino_muestra_su_pantalla_con_la_barra_visible_y_marcado_como_actual(
        DestinoPrincipal destino, Type pantalla)
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Ajustes);

        await _e.Navegacion.IrADestinoAsync(destino);

        Assert.IsType(pantalla, _e.Navegacion.Visible);
        Assert.True(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(destino, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task La_app_arranca_en_Firmar_con_la_barra_visible()
    {
        await _e.ElegirCertificadoAsync();

        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.True(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(DestinoPrincipal.Firmar, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task Elegir_Firmar_vuelve_a_la_misma_Mesa()
    {
        await _e.Navegacion.IniciarAsync();
        var mesa = _e.Navegacion.Visible;
        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.MisCertificados);

        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Firmar);

        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
        Assert.Same(mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Elegir_el_destino_que_ya_se_ve_no_lo_abre_otra_vez()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Ajustes);
        var ajustes = _e.Navegacion.Visible;

        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Ajustes);

        Assert.Same(ajustes, _e.Navegacion.Visible);
        Assert.Equal(0, _e.Navegacion.PantallasRetiradas);
    }

    [Fact]
    public async Task Los_enlaces_de_la_Mesa_a_un_destino_tambien_muestran_la_barra_con_ese_destino()
    {
        await _e.Navegacion.IniciarAsync();

        await _e.Navegacion.NavigateTo<VerificarViewModel>(_e.Entorno.Pdf("Firmado.pdf"));

        Assert.True(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(DestinoPrincipal.Verificar, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task La_configuracion_inicial_oculta_la_barra_y_al_terminarla_la_Mesa_la_muestra()
    {
        using var e = Nuevo(primeraVez: true);
        await e.Crear<Arranque>().IniciarAsync();

        var bienvenida = Assert.IsType<BienvenidaViewModel>(e.Navegacion.Visible);
        SinBarra(e);
        await bienvenida.EmpezarCommand.ExecuteAsync(null);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        SinBarra(e);
        await importar.AbrirArchivoAsync(e.Certificado());
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        var crear = Assert.IsType<CrearFirmaViewModel>(e.Navegacion.Visible);
        SinBarra(e);
        crear.IniciarTrazo(10, 20);
        crear.AgregarPunto(30, 40);
        await crear.TerminarTrazoAsync();

        await crear.GuardarCommand.ExecuteAsync(null);

        Assert.IsType<MesaViewModel>(e.Navegacion.Visible);
        Assert.True(e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(DestinoPrincipal.Firmar, e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task El_flujo_de_firma_oculta_la_barra_y_Firmar_otro_vuelve_a_la_Mesa_con_ella()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
        SinBarra(_e);
        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        SinBarra(_e);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        SinBarra(_e);

        await firmado.FirmarOtroCommand.ExecuteAsync(null);

        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.True(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(DestinoPrincipal.Firmar, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task Un_destino_abierto_de_paso_desde_el_flujo_de_firma_no_muestra_la_barra()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var colocar = Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);

        await colocar.VerFirmasCommand.ExecuteAsync(null);

        Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        SinBarra(_e);
    }

    [Fact]
    public async Task Arrancar_con_un_PDF_desde_el_Explorador_va_a_Colocar_sin_barra()
    {
        await _e.ElegirCertificadoAsync();
        await _explorador.FirmarConFirmathAsync(_e.Entorno.Pdf("Contrato.pdf"));

        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
        SinBarra(_e);
    }

    [Fact]
    public async Task Arrancar_con_un_PDF_la_primera_vez_va_a_la_Bienvenida_sin_barra()
    {
        using var e = Nuevo(primeraVez: true);
        await _explorador.FirmarConFirmathAsync(e.Entorno.Pdf("Contrato.pdf"));

        await e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<BienvenidaViewModel>(e.Navegacion.Visible);
        SinBarra(e);
    }

    [Fact]
    public void La_barra_se_anuncia_como_Secciones_y_nombra_sus_destinos_como_el_diseno()
    {
        Assert.Equal("Secciones", TextosDeLaBarra.Secciones);
        Assert.Equal("Firmar", TextosDeLaBarra.De(DestinoPrincipal.Firmar));
        Assert.Equal("Verificar", TextosDeLaBarra.De(DestinoPrincipal.Verificar));
        Assert.Equal("Mis certificados", TextosDeLaBarra.De(DestinoPrincipal.MisCertificados));
        Assert.Equal("Ajustes", TextosDeLaBarra.De(DestinoPrincipal.Ajustes));
    }

    private static void SinBarra(Escenario e)
    {
        Assert.False(e.Navegacion.NavegacionPrincipalVisible);
        Assert.Null(e.Navegacion.DestinoActual);
    }
}
