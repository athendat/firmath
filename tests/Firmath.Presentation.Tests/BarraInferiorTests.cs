// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Movil;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Presentation.Verificar;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// La barra inferior de Android (ADR 0005): la misma regla de visibilidad que la barra lateral de Windows, la sección
/// actual a la vista, y Atrás del sistema desde una sección que lleva a la Mesa. La barra la dibuja MAUI; aquí se
/// prueba el estado de navegación al que se enlaza.
/// </summary>
public sealed class BarraInferiorTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    [Theory]
    [InlineData(DestinoPrincipal.Verificar, typeof(VerificarViewModel))]
    [InlineData(DestinoPrincipal.MisCertificados, typeof(CertificadosViewModel))]
    [InlineData(DestinoPrincipal.Ajustes, typeof(AjustesViewModel))]
    public async Task Atras_desde_una_seccion_va_a_la_Mesa_con_la_barra_en_Firmar(DestinoPrincipal seccion, Type pantalla)
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.IrADestinoAsync(seccion);
        Assert.IsType(pantalla, _e.Navegacion.Visible);
        Assert.True(_e.Navegacion.PuedeVolver);

        await _e.Navegacion.VolverAsync();

        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.True(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(DestinoPrincipal.Firmar, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task Atras_en_la_Mesa_no_tiene_a_donde_volver_y_la_app_sale()
    {
        await _e.Navegacion.IniciarAsync();

        Assert.False(_e.Navegacion.PuedeVolver);
        Assert.Equal(DestinoPrincipal.Firmar, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task Cambiar_de_seccion_deja_la_Mesa_sola_o_con_una_seccion_encima()
    {
        await _e.Navegacion.IniciarAsync();

        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Ajustes);
        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Verificar);
        Assert.Equal([typeof(MesaViewModel), typeof(VerificarViewModel)], _e.Navegacion.Pila);
        Assert.Equal(DestinoPrincipal.Verificar, _e.Navegacion.DestinoActual);

        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Firmar);
        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Verificar_desde_la_barra_abre_vacia_sin_error_y_sin_archivo()
    {
        await _e.Navegacion.IniciarAsync();

        await _e.Navegacion.IrADestinoAsync(DestinoPrincipal.Verificar);

        var verificar = Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        Assert.False(verificar.HayError);
        Assert.Equal(string.Empty, verificar.NombreDelArchivo);
        Assert.False(verificar.HayArchivo);
    }

    [Fact]
    public async Task Un_PDF_compartido_mientras_la_app_arranca_va_a_Colocar_sin_barra()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();

        await _e.Crear<RecibirArchivo>().RecibirAsync(_e.Entorno.Pdf("Contrato.pdf"));

        Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
        Assert.False(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Null(_e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task Firmar_otro_vuelve_a_la_Mesa_con_la_barra_en_Firmar()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.False(_e.Navegacion.NavegacionPrincipalVisible);

        await firmado.FirmarOtroCommand.ExecuteAsync(null);

        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.True(_e.Navegacion.NavegacionPrincipalVisible);
        Assert.Equal(DestinoPrincipal.Firmar, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public void El_elemento_de_Mis_certificados_se_llama_Certificados_y_el_elegido_se_anuncia_como_tal()
    {
        Assert.Equal("Certificados", TextosMovil.BarraCertificados);
        Assert.Equal("Verificar, elegido", TextosMovil.BarraElegido("Verificar"));
    }
}
