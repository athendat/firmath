// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 de Bienvenida, Crear mi firma y Colocar en Android: los mismos ViewModels de Windows con los textos
/// del diseño móvil (dedo, teléfono, pellizcar) y sin la columna de miniaturas.
/// </summary>
public sealed class CrearFirmaYColocarEnElTelefonoTests : IDisposable
{
    private readonly Escenario _e;

    public CrearFirmaYColocarEnElTelefonoTests() => _e = Nuevo(primeraVez: false);

    public void Dispose() => _e.Dispose();

    private static Escenario Nuevo(bool primeraVez) => new(primeraVez: primeraVez, plataforma: s => s
        .AddSingleton<ITextosDeBienvenida, TextosDeBienvenidaMovil>()
        .AddSingleton<ITextosDeCrearFirma, TextosDeCrearFirmaMovil>()
        .AddSingleton<ITextosDeColocar, TextosDeColocarMovil>());

    private async Task<ColocarViewModel> LlegarAColocarAsync(string? pdf = null)
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = pdf ?? _e.Entorno.Pdf("Contrato.pdf", paginas: 3);
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
    }

    // ----- Bienvenida -----

    [Fact]
    public void La_Bienvenida_del_telefono_dice_que_todo_pasa_en_el_telefono()
    {
        var vm = _e.Crear<BienvenidaViewModel>();

        Assert.Equal(
            "Abre un PDF, coloca tu firma y fírmalo con tu certificado cubano. Todo pasa en tu teléfono, sin conexión.",
            vm.Cuerpo);
        Assert.Equal("Tu certificado .p12 o .pfx, guardado en el teléfono", vm.NecesitaCertificado);
        Assert.Equal("La contraseña de ese certificado. No la guardamos.", vm.NecesitaContrasena);
        Assert.Equal("Empezar", vm.EmpezarTexto);
        Assert.Equal("Unos 2 minutos, solo la primera vez", vm.Tiempo);
    }

    [Fact]
    public async Task La_primera_vez_en_el_telefono_va_de_Bienvenida_a_Importar_a_Crear_mi_firma_y_a_la_Mesa()
    {
        using var e = Nuevo(primeraVez: true);
        await e.Crear<Arranque>().IniciarAsync();
        var bienvenida = Assert.IsType<BienvenidaViewModel>(e.Navegacion.Visible);

        await bienvenida.EmpezarCommand.ExecuteAsync(null);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        await importar.AbrirArchivoAsync(e.Certificado());
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        var crear = Assert.IsType<CrearFirmaViewModel>(e.Navegacion.Visible);

        // Con el dedo: un trazo de varios puntos en el lienzo.
        crear.IniciarTrazo(20, 120);
        crear.AgregarPunto(60, 80);
        crear.AgregarPunto(120, 150);
        await crear.TerminarTrazoAsync();
        Assert.True(crear.PuedeGuardar);
        await crear.GuardarCommand.ExecuteAsync(null);

        Assert.IsType<MesaViewModel>(e.Navegacion.Visible);
        Assert.Equal(TipoDeApariencia.Trazo, e.Apariencias.Guardada!.Tipo);
        Assert.Equal(CrearFirmaViewModel.AnchoDelLienzo, e.Apariencias.Guardada.AnchoDelLienzo);
    }

    // ----- Crear mi firma -----

    [Fact]
    public void Crear_mi_firma_usa_los_textos_del_dedo_la_camara_y_la_galeria()
    {
        var vm = _e.Crear<CrearFirmaViewModel>();

        Assert.Equal("Lienzo para dibujar tu firma con el dedo", vm.LienzoAccesible);
        Assert.Equal("Firma aquí con el dedo", vm.LienzoVacio);
        Assert.Equal("Gira el teléfono para tener más espacio.", vm.LienzoAyuda);
        Assert.Equal("Fotografiar mi firma en papel", vm.ImagenZona);
        Assert.Equal("o elegir una imagen de la galería", vm.ImagenFormatos);
        // Lo demás es lo mismo que en Windows.
        Assert.Equal("Acompaña tu firma con", vm.AcompanaTitulo);
        Assert.Equal("Guardar firma", vm.GuardarTexto);
        Assert.Equal("Crea tu firma", vm.Titulo);
    }

    // ----- Colocar -----

    [Fact]
    public async Task Colocar_usa_los_textos_del_diseno_movil_y_Continuar_empieza_desactivado()
    {
        var vm = await LlegarAColocarAsync();

        Assert.Equal("Paso 2 de 3 · Colocar", vm.Etapa);
        Assert.Equal("Toca donde quieres que aparezca tu firma. Pellizca para ampliar.", vm.Pista);
        Assert.Equal("Firmar sin que se vea en la página", vm.InvisibleTexto);
        Assert.Equal("La firma con tu certificado se añade igual.", vm.InvisibleAyuda);
        Assert.Equal("Tu firma colocada. Arrástrala con el dedo.", vm.RecuadroAccesible);
        Assert.Equal("Tu firma", vm.TuFirmaTitulo);
        Assert.Equal("Cambiar", vm.CambiarAparienciaTexto);
        Assert.False(vm.PuedeContinuar);
        Assert.False(vm.ContinuarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Al_tocar_la_pagina_la_firma_queda_colocada_y_la_pista_lo_dice()
    {
        var vm = await LlegarAColocarAsync();
        await vm.SeleccionarPaginaCommand.ExecuteAsync(3);

        vm.ColocarEn(300, 600);

        Assert.Equal(
            "Firma colocada en la página 3. Arrástrala o usa las esquinas para cambiar su tamaño.", vm.Pista);
        Assert.True(vm.PuedeContinuar);
        Assert.True(vm.ContinuarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Firmar_sin_firma_visible_activa_Continuar_y_la_pista_lo_explica()
    {
        var vm = await LlegarAColocarAsync();

        vm.FirmarInvisible = true;

        Assert.Equal("Firmarás sin firma visible. Tu certificado firma el documento igual.", vm.Pista);
        Assert.True(vm.PuedeContinuar);
    }

    [Fact]
    public async Task En_el_telefono_no_se_dibujan_miniaturas_y_se_pasa_de_pagina_con_anterior_y_siguiente()
    {
        var vm = await LlegarAColocarAsync();

        // Solo la página visible se pide al visor: no hay columna de miniaturas.
        Assert.Empty(vm.Miniaturas);
        Assert.Equal([(1, 1632)], _e.Paginas.Peticiones.Select(p => (p.Pagina, p.Ancho)));
        Assert.Equal("Página 1 de 3", vm.PaginaDeTotal);
        Assert.Equal("Página anterior", vm.PaginaAnteriorTexto);
        Assert.Equal("Página siguiente", vm.PaginaSiguienteTexto);
        Assert.False(vm.PaginaAnteriorCommand.CanExecute(null));
        Assert.True(vm.PaginaSiguienteCommand.CanExecute(null));

        await vm.PaginaSiguienteCommand.ExecuteAsync(null);
        await vm.PaginaSiguienteCommand.ExecuteAsync(null);

        Assert.Equal(3, vm.PaginaVisible);
        Assert.Equal("Página 3 de 3", vm.PaginaDeTotal);
        Assert.False(vm.PaginaSiguienteCommand.CanExecute(null));
        Assert.True(vm.PaginaAnteriorCommand.CanExecute(null));

        await vm.PaginaAnteriorCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.PaginaVisible);
        Assert.Equal(RenderizadorDePaginasSimulado.PngDe(2, 1632), vm.ImagenDePagina);
    }

    [Fact]
    public async Task Se_salta_a_la_primera_y_a_la_ultima_pagina_y_se_puede_solo_si_hay_a_donde_ir()
    {
        var vm = await LlegarAColocarAsync();

        Assert.Equal("Primera página", vm.PrimeraPaginaTexto);
        Assert.Equal("Última página", vm.UltimaPaginaTexto);
        Assert.False(vm.PrimeraPaginaCommand.CanExecute(null));
        Assert.True(vm.UltimaPaginaCommand.CanExecute(null));

        await vm.UltimaPaginaCommand.ExecuteAsync(null);

        Assert.Equal(3, vm.PaginaVisible);
        Assert.Equal("Página 3 de 3", vm.PaginaDeTotal);
        Assert.True(vm.PrimeraPaginaCommand.CanExecute(null));
        Assert.False(vm.UltimaPaginaCommand.CanExecute(null));

        await vm.PaginaAnteriorCommand.ExecuteAsync(null);

        Assert.True(vm.PrimeraPaginaCommand.CanExecute(null));
        Assert.True(vm.UltimaPaginaCommand.CanExecute(null));

        await vm.PrimeraPaginaCommand.ExecuteAsync(null);

        Assert.Equal(1, vm.PaginaVisible);
        Assert.False(vm.PrimeraPaginaCommand.CanExecute(null));
        Assert.True(vm.UltimaPaginaCommand.CanExecute(null));
    }

    [Fact]
    public async Task La_colocacion_se_recuerda_al_cambiar_de_pagina_y_volver()
    {
        var vm = await LlegarAColocarAsync();
        await vm.SeleccionarPaginaCommand.ExecuteAsync(2);
        vm.ColocarEn(300, 400);
        var (x, y, ancho) = (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho);

        await vm.PaginaAnteriorCommand.ExecuteAsync(null);
        Assert.False(vm.RecuadroVisible);
        Assert.True(vm.HayRecuadro);
        Assert.True(vm.PuedeContinuar);

        await vm.PaginaSiguienteCommand.ExecuteAsync(null);

        Assert.True(vm.RecuadroVisible);
        Assert.Equal((x, y, ancho), (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho));
    }

    [Fact]
    public async Task Con_una_certificacion_que_no_admite_mas_firmas_no_se_puede_colocar_ni_continuar()
    {
        var certificado = _e.Entorno.Ruta("Certificado.pdf");
        Fixtures.CertificarSinCambios(_e.Entorno.Pdf("Contrato.pdf"), certificado);

        var vm = await LlegarAColocarAsync(certificado);

        Assert.True(vm.NoAdmiteMasFirmas);
        Assert.Equal("No admite más firmas", vm.NoAdmitePalabra);
        Assert.Equal("Ver", vm.VerFirmasTexto);
        vm.ColocarEn(300, 400);
        Assert.False(vm.HayRecuadro);
        vm.FirmarInvisible = true;
        Assert.False(vm.PuedeContinuar);
    }

    [Fact]
    public async Task Si_el_PDF_ya_tiene_una_firma_avisa_con_Ya_tiene_y_Ver_y_no_deja_colocar_encima()
    {
        _e.Renderizador.Devolver = Entorno.Png();
        var primero = await LlegarAColocarAsync();
        primero.ColocarEn(300, 400);
        await primero.ContinuarCommand.ExecuteAsync(null);
        var confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        await _e.Navegacion.VolverALaMesaAsync();
        _e.Picker.Pdf = Path.Combine(_e.Carpeta, "Contrato_firmado.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var vm = Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);

        Assert.True(vm.HayAvisoDeFirmas);
        Assert.Equal("Ya tiene 1 firma no comprobada de María Pérez Díaz", vm.AvisoAntes + vm.AvisoDestacado + vm.AvisoDespues);
        Assert.Equal("Ver", vm.VerFirmasTexto);

        vm.ColocarEn(320, 420);

        Assert.True(vm.EncimaDeOtraFirma);
        Assert.False(vm.PuedeContinuar);
    }

    [Fact]
    public async Task Cambiar_lleva_a_Crear_mi_firma_y_al_guardar_se_vuelve_a_Colocar()
    {
        var vm = await LlegarAColocarAsync();

        await vm.CambiarAparienciaCommand.ExecuteAsync(null);
        var crear = Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
        Assert.True(crear.EsEdicion);
        await crear.GuardarCommand.ExecuteAsync(null);

        Assert.Same(vm, _e.Navegacion.Visible);
    }

    [Fact]
    public void Los_textos_del_telefono_se_resuelven_por_la_composicion()
    {
        Assert.IsType<TextosDeColocarMovil>(_e.Crear<ITextosDeColocar>());
        Assert.NotNull(_e.Crear<ITextosDeCertificados>());
    }
}
