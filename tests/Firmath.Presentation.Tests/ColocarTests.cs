// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Colocar;
using Firmath.Core.Pdf;
using Firmath.Pdf.IText;
using Firmath.Presentation.Confirmar;
using Firmath.Core.Verificacion;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Verificar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>S3 de Colocar (paso 2): Core y motor reales, con el visor de páginas simulado.</summary>
public sealed class ColocarTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task<ColocarViewModel> LlegarAColocarAsync(string? pdf = null)
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = pdf ?? _e.Entorno.Pdf("Contrato.pdf", paginas: 3);
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Al_abrir_un_PDF_se_llega_a_Colocar_con_los_textos_del_diseno_y_Continuar_desactivado()
    {
        var vm = await LlegarAColocarAsync();

        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel)], _e.Navegacion.Pila);
        Assert.Equal("Contrato.pdf", vm.NombreDelDocumento);
        Assert.Equal("Paso 2 de 3", vm.Etapa);
        Assert.Equal("Pasos", vm.PasosAccesible);
        Assert.Equal("Abrir", vm.PasoAbrir);
        Assert.Equal("Colocar", vm.PasoColocar);
        Assert.Equal("Firmar", vm.PasoFirmar);
        Assert.Equal("Cancelar", vm.CancelarTexto);
        Assert.Equal("Páginas", vm.PaginasAccesible);
        Assert.Equal("Haz clic donde quieres que aparezca tu firma", vm.Pista);
        Assert.Equal("Tu firma", vm.TuFirmaTitulo);
        Assert.Equal("Cambiar apariencia", vm.CambiarAparienciaTexto);
        Assert.Equal("Firmar sin que se vea la firma en la página", vm.InvisibleTexto);
        Assert.Equal("La firma con tu certificado se añade igual.", vm.InvisibleAyuda);
        Assert.Equal("Arrástrala o muévela con las flechas. Usa las esquinas para cambiar su tamaño.", vm.AyudaMover);
        Assert.Equal("No se puede colocar encima de una firma existente.", vm.AyudaEncima);
        Assert.Equal("Continuar", vm.ContinuarTexto);
        Assert.Equal("Atrás", vm.AtrasTexto);
        Assert.False(vm.PuedeContinuar);
        Assert.False(vm.ContinuarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Muestra_la_pagina_con_su_tamano_y_las_miniaturas_y_salta_a_la_que_se_elige()
    {
        var ruta = _e.Entorno.Pdf("Contrato.pdf", paginas: 3);
        var vm = await LlegarAColocarAsync(ruta);

        Assert.Equal(["Página 1", "Página 2", "Página 3"], vm.Miniaturas.Select(m => m.Etiqueta));
        Assert.Equal(["1", "2", "3"], vm.Miniaturas.Select(m => m.Texto));
        Assert.Equal(1, vm.PaginaVisible);
        Assert.Equal((612d, 792d), (vm.AnchoDePagina, vm.AltoDePagina));
        // Al doble de 96 ppp: 612 pt × 96/72 × 2 = 1632 px de ancho.
        Assert.Equal(RenderizadorDePaginasSimulado.PngDe(1, 1632), vm.ImagenDePagina);
        Assert.All(vm.Miniaturas, m => Assert.Equal(RenderizadorDePaginasSimulado.PngDe(m.Numero, 168), m.Imagen));
        Assert.All(_e.Paginas.Peticiones, p => Assert.Equal(ruta, p.Ruta));
        Assert.True(vm.Miniaturas[0].Actual);

        await vm.SeleccionarPaginaCommand.ExecuteAsync(2);

        Assert.Equal(2, vm.PaginaVisible);
        Assert.Equal(RenderizadorDePaginasSimulado.PngDe(2, 1632), vm.ImagenDePagina);
        Assert.Equal([false, true, false], vm.Miniaturas.Select(m => m.Actual));
    }

    [Fact]
    public async Task Un_clic_pone_la_apariencia_centrada_y_activa_Continuar()
    {
        var vm = await LlegarAColocarAsync();
        await vm.SeleccionarPaginaCommand.ExecuteAsync(3);

        vm.ColocarEn(300, 600);

        // 180 × 72 pt (la proporción por defecto, 2,5) centrado en el clic.
        Assert.Equal((210d, 564d, 180d, 72d), (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho, vm.RecuadroAlto));
        Assert.True(vm.RecuadroVisible);
        Assert.Equal("Firma colocada en la página 3. Puedes moverla o cambiar su tamaño.", vm.Pista);
        Assert.Equal("Tu firma colocada. Muévela con las flechas.", vm.RecuadroAccesible);
        Assert.Equal("Quitar firma", vm.QuitarTexto);
        Assert.True(vm.PuedeContinuar);
        Assert.True(vm.ContinuarCommand.CanExecute(null));

        vm.QuitarCommand.Execute(null);

        Assert.False(vm.HayRecuadro);
        Assert.False(vm.PuedeContinuar);
        Assert.Equal("Haz clic donde quieres que aparezca tu firma", vm.Pista);
    }

    [Fact]
    public async Task La_apariencia_toma_la_proporcion_de_su_PNG()
    {
        _e.Apariencias.Guardada = Escenario.AparienciaDeEjemplo() with { Png = Entorno.Png(300, 100, new byte[300 * 100 * 4]) };
        var vm = await LlegarAColocarAsync();

        vm.ColocarEn(300, 400);

        Assert.Equal((180d, 60d), (vm.RecuadroAncho, vm.RecuadroAlto));
    }

    [Fact]
    public async Task Con_el_teclado_se_coloca_en_el_centro_se_mueve_con_las_flechas_y_no_sale_de_la_pagina()
    {
        var vm = await LlegarAColocarAsync();

        vm.ColocarEnElCentro();
        Assert.Equal((216d, 360d), (vm.RecuadroX, vm.RecuadroY));

        vm.Mover(2, -10);
        Assert.Equal((218d, 350d), (vm.RecuadroX, vm.RecuadroY));

        vm.Mover(-1000, 1000);
        Assert.Equal((0d, 720d), (vm.RecuadroX, vm.RecuadroY));

        vm.CambiarTamano(20);
        Assert.Equal((200d, 80d), (vm.RecuadroAncho, vm.RecuadroAlto));
        Assert.Equal(712d, vm.RecuadroY);
    }

    [Fact]
    public async Task Arrastrar_una_esquina_cambia_el_tamano_con_la_opuesta_fija_y_la_misma_proporcion()
    {
        var vm = await LlegarAColocarAsync();
        vm.ColocarEn(300, 400); // 210, 364, 180 × 72

        vm.ArrastrarEsquina(EsquinaDelRecuadro.AbajoDerecha, 460, 400);
        Assert.Equal((210d, 364d, 250d, 100d), (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho, vm.RecuadroAlto));

        vm.ArrastrarEsquina(EsquinaDelRecuadro.ArribaIzquierda, 400, 450);
        Assert.Equal((400d, 440d, 60d, 24d), (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho, vm.RecuadroAlto));

        // Nunca más pequeña que el mínimo.
        vm.ArrastrarEsquina(EsquinaDelRecuadro.ArribaIzquierda, 459, 463);
        Assert.Equal(36d, vm.RecuadroAncho);

        vm.MoverA(100, 100);
        Assert.Equal((100d, 100d), (vm.RecuadroX, vm.RecuadroY));
    }

    [Fact]
    public async Task Una_pagina_girada_se_ve_con_el_ancho_y_el_alto_cambiados()
    {
        var vm = await LlegarAColocarAsync(_e.Entorno.Pdf("Girado.pdf", paginas: 1, rotacion: 90));

        Assert.Equal((792d, 612d), (vm.AnchoDePagina, vm.AltoDePagina));
    }

    [Fact]
    public async Task Si_el_visor_no_puede_dibujar_la_pagina_queda_en_blanco_y_se_puede_colocar_igual()
    {
        _e.Paginas.Falla = true;
        var vm = await LlegarAColocarAsync();

        vm.ColocarEn(300, 400);

        Assert.Null(vm.ImagenDePagina);
        Assert.True(vm.PuedeContinuar);
    }

    [Fact]
    public async Task La_firma_visible_de_principio_a_fin_deja_la_apariencia_en_la_pagina_y_el_sitio_elegidos()
    {
        _e.Renderizador.Devolver = Entorno.Png(5, 2, new byte[5 * 2 * 4]); // 2,5: la proporción por defecto
        var vm = await LlegarAColocarAsync();
        await vm.SeleccionarPaginaCommand.ExecuteAsync(3);
        vm.ColocarEn(300, 600); // 210, 564, 180 × 72 en la página tal como se ve

        await vm.ContinuarCommand.ExecuteAsync(null);

        var confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Firmarás Contrato.pdf en la página 3, con el certificado de María Pérez Díaz.", confirmar.Resumen);
        Assert.True(confirmar.PuedeCambiarColocacion);
        Assert.Equal("Cambiar", confirmar.CambiarTexto);
        Assert.Equal(_e.Apariencias.Guardada!.Png, confirmar.AparienciaPng);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;

        await confirmar.FirmarCommand.ExecuteAsync(null);

        Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        var firmado = File.ReadAllBytes(Path.Combine(_e.Carpeta, "Contrato_firmado.pdf"));
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(firmado)).Integra);
        Assert.Matches(@"/Subtype\s*/Image", System.Text.Encoding.Latin1.GetString(firmado));
        var campo = Assert.Single(new ITextPdfEngine().Abrir(Path.Combine(_e.Carpeta, "Contrato_firmado.pdf"), null).CamposDeFirma);
        Assert.Equal(3, campo.Pagina);
        // En el espacio del PDF el origen está abajo: 792 − 564 − 72 = 156.
        Assert.Equal(new CajaPdf(210, 156, 390, 228), campo.Rectangulo);
    }

    /// <summary>Firma visible por el flujo de la app (página 1, 210, 364, 180 × 72) y vuelve a la Mesa con el firmado.</summary>
    private async Task<string> FirmarVisibleYVolverALaMesaAsync()
    {
        _e.Renderizador.Devolver = Entorno.Png(5, 2, new byte[5 * 2 * 4]); // 2,5: la proporción por defecto
        var vm = await LlegarAColocarAsync();
        vm.ColocarEn(300, 400);
        await vm.ContinuarCommand.ExecuteAsync(null);
        var confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        await _e.Navegacion.VolverALaMesaAsync();
        return Path.Combine(_e.Carpeta, "Contrato_firmado.pdf");
    }

    /// <summary>En Colocar con un PDF ya firmado: «Ver firmas» y devuelve la pantalla de Verificar que se abre.</summary>
    private async Task<VerificarViewModel> VerFirmasDesdeColocarAsync(ColocarViewModel colocar)
    {
        await colocar.VerFirmasCommand.ExecuteAsync(null);
        return Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
    }

    private async Task<ColocarViewModel> AbrirDesdeLaMesaAsync(string pdf)
    {
        _e.Picker.Pdf = pdf;
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task No_deja_colocar_la_apariencia_encima_de_una_firma_existente()
    {
        var firmado = await FirmarVisibleYVolverALaMesaAsync();
        var vm = await AbrirDesdeLaMesaAsync(firmado);

        var existente = Assert.Single(vm.FirmasExistentes);
        Assert.Equal((210d, 364d, 180d, 72d), (existente.X, existente.Y, existente.Ancho, existente.Alto));
        Assert.Equal("Firma existente", existente.Etiqueta);

        vm.ColocarEn(320, 420);

        Assert.True(vm.EncimaDeOtraFirma);
        Assert.Equal("No se puede colocar encima de una firma existente.", vm.AyudaEncima);
        Assert.False(vm.PuedeContinuar);
        Assert.False(vm.ContinuarCommand.CanExecute(null));

        vm.MoverA(210, 500);

        Assert.False(vm.EncimaDeOtraFirma);
        Assert.True(vm.PuedeContinuar);
    }

    [Fact]
    public async Task Sin_firmas_no_hay_aviso()
    {
        var vm = await LlegarAColocarAsync();

        Assert.False(vm.HayAvisoDeFirmas);
    }

    [Fact]
    public async Task Si_el_PDF_ya_tiene_una_firma_lo_avisa_con_su_estado_y_Ver_firmas_lleva_a_Verificar_y_vuelve()
    {
        var firmado = await FirmarVisibleYVolverALaMesaAsync();
        var vm = await AbrirDesdeLaMesaAsync(firmado);

        // El certificado de prueba es autofirmado: su autoridad no es de confianza y la firma queda No comprobada.
        Assert.True(vm.HayAvisoDeFirmas);
        Assert.Equal("Este PDF ya tiene 1 firma no comprobada de María Pérez Díaz. ", vm.AvisoAntes + vm.AvisoDestacado + vm.AvisoDespues);
        Assert.Equal("1 firma no comprobada", vm.AvisoDestacado);
        Assert.Equal(EstadoDeFirma.NoComprobada, vm.AvisoEstado);
        Assert.Equal("Ver firmas", vm.VerFirmasTexto);
        Assert.False(vm.NoAdmiteMasFirmas);

        await vm.VerFirmasCommand.ExecuteAsync(null);

        Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        await _e.Navegacion.VolverAsync();
        Assert.Same(vm, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Ver_firmas_desde_Colocar_se_sale_volviendo_a_Colocar_y_no_a_la_Mesa()
    {
        var firmado = await FirmarVisibleYVolverALaMesaAsync();
        var colocar = await AbrirDesdeLaMesaAsync(firmado);
        var verificar = await VerFirmasDesdeColocarAsync(colocar);

        Assert.Equal("Volver a Colocar", verificar.VolverTexto);

        await verificar.VolverCommand.ExecuteAsync(null);

        Assert.Same(colocar, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Atras_desde_Verificar_abierto_desde_Colocar_vuelve_a_Colocar()
    {
        var firmado = await FirmarVisibleYVolverALaMesaAsync();
        var colocar = await AbrirDesdeLaMesaAsync(firmado);
        var verificar = await VerFirmasDesdeColocarAsync(colocar);

        Assert.True(verificar.AtrasCommand.CanExecute(null));

        await verificar.AtrasCommand.ExecuteAsync(null);

        Assert.Same(colocar, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Ver_firmas_y_volver_conserva_el_documento_la_pagina_la_posicion_y_el_tamano_de_la_firma()
    {
        var firmado = await FirmarVisibleYVolverALaMesaAsync();
        var colocar = await AbrirDesdeLaMesaAsync(firmado);
        await colocar.SeleccionarPaginaCommand.ExecuteAsync(2);
        colocar.ColocarEn(300, 400);
        colocar.CambiarTamano(20);
        var antes = (colocar.NombreDelDocumento, colocar.PaginaVisible, colocar.RecuadroX, colocar.RecuadroY, colocar.RecuadroAncho, colocar.RecuadroAlto);

        var verificar = await VerFirmasDesdeColocarAsync(colocar);
        await verificar.VolverCommand.ExecuteAsync(null);

        Assert.Same(colocar, _e.Navegacion.Visible);
        Assert.Equal(antes, (colocar.NombreDelDocumento, colocar.PaginaVisible, colocar.RecuadroX, colocar.RecuadroY, colocar.RecuadroAncho, colocar.RecuadroAlto));
        Assert.True(colocar.RecuadroVisible);
    }

    [Fact]
    public async Task Con_una_certificacion_que_no_admite_mas_firmas_lo_dice_en_lacre_y_no_deja_continuar()
    {
        var certificado = _e.Entorno.Ruta("Certificado.pdf");
        Fixtures.CertificarSinCambios(_e.Entorno.Pdf("Contrato.pdf"), certificado);

        var vm = await LlegarAColocarAsync(certificado);

        Assert.True(vm.NoAdmiteMasFirmas);
        Assert.Equal("No admite más firmas", vm.NoAdmitePalabra);
        Assert.Equal("Quien firmó este documento no permite añadir firmas.", vm.NoAdmiteFrase);
        Assert.Equal("Ver firmas", vm.VerFirmasTexto);
        Assert.False(vm.PuedeColocar);

        vm.ColocarEn(300, 400);
        Assert.False(vm.HayRecuadro);
        vm.FirmarInvisible = true;

        Assert.False(vm.PuedeContinuar);
        Assert.False(vm.ContinuarCommand.CanExecute(null));
        await vm.VerFirmasCommand.ExecuteAsync(null);
        Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Cambiar_en_Confirmar_vuelve_a_Colocar_con_el_recuadro_y_desde_ahi_se_puede_firmar_invisible()
    {
        var vm = await LlegarAColocarAsync();
        vm.ColocarEn(300, 400);
        await vm.ContinuarCommand.ExecuteAsync(null);
        var confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);

        await confirmar.CambiarColocacionCommand.ExecuteAsync(null);

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.True(vm.RecuadroVisible);
        Assert.Equal((210d, 364d), (vm.RecuadroX, vm.RecuadroY));

        // Colocar dibuja la miniatura al llegar; la firma invisible no debe dibujar nada más desde aquí.
        var dibujosAntesDeInvisible = _e.Renderizador.Solicitudes.Count;
        vm.FirmarInvisible = true;

        Assert.False(vm.RecuadroVisible);
        Assert.Equal("Firmarás sin firma visible. Tu certificado firma el documento igual.", vm.Pista);
        Assert.True(vm.PuedeContinuar);
        await vm.ContinuarCommand.ExecuteAsync(null);
        confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel), typeof(ConfirmarViewModel)], _e.Navegacion.Pila);
        Assert.Equal("Firmarás Contrato.pdf sin firma visible, con el certificado de María Pérez Díaz.", confirmar.Resumen);
        Assert.Null(confirmar.AparienciaPng);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;

        await confirmar.FirmarCommand.ExecuteAsync(null);

        var ruta = Path.Combine(_e.Carpeta, "Contrato_firmado.pdf");
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(ruta))).Integra);
        Assert.DoesNotMatch(@"/Subtype\s*/Image", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(ruta)));
        Assert.Equal(dibujosAntesDeInvisible, _e.Renderizador.Solicitudes.Count);
        var campo = Assert.Single(new ITextPdfEngine().Abrir(ruta, null).CamposDeFirma);
        Assert.True(campo.Rectangulo is null || campo.Rectangulo.Value.Vacia);
    }

    [Fact]
    public async Task Tu_firma_y_el_recuadro_usan_la_apariencia_regenerada_y_no_el_PNG_antiguo_guardado()
    {
        var antiguo = Entorno.Png(); // lo que se guardó con una versión que pintaba «Firmado digitalmente»
        var regenerado = Entorno.Png(300, 100, new byte[300 * 100 * 4]);
        _e.Apariencias.Guardada = Escenario.AparienciaDeEjemplo() with { Png = antiguo };
        _e.Renderizador.Devolver = regenerado;

        var vm = await LlegarAColocarAsync();

        Assert.Equal(regenerado, vm.AparienciaPng);
        Assert.Equal(_e.Apariencias.Guardada!.Trazos, _e.Renderizador.Ultima.Trazos);
        Assert.Empty(_e.Renderizador.Ultima.Lineas);
    }

    [Fact]
    public async Task Si_el_motor_no_puede_regenerar_la_apariencia_Colocar_sigue_con_el_PNG_guardado()
    {
        var guardado = Entorno.Png();
        _e.Apariencias.Guardada = Escenario.AparienciaDeEjemplo() with { Png = guardado };
        _e.Renderizador.Falla = true;

        var vm = await LlegarAColocarAsync();

        Assert.Equal(guardado, vm.AparienciaPng);
        Assert.True(vm.HayApariencia);
    }

    [Fact]
    public async Task Cambiar_apariencia_lleva_a_editar_la_firma_y_al_guardar_vuelve_con_la_nueva_sin_perder_el_sitio()
    {
        var vm = await LlegarAColocarAsync();
        vm.ColocarEn(300, 400); // 210, 364, 180 × 72 con la proporción por defecto

        await vm.CambiarAparienciaCommand.ExecuteAsync(null);

        var crear = Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
        var nueva = Entorno.Png(300, 100, new byte[300 * 100 * 4]);
        _e.Renderizador.Devolver = nueva;
        await crear.GuardarCommand.ExecuteAsync(null);

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel)], _e.Navegacion.Pila);
        Assert.Equal(nueva, vm.AparienciaPng);
        Assert.Equal((210d, 364d, 180d, 60d), (vm.RecuadroX, vm.RecuadroY, vm.RecuadroAncho, vm.RecuadroAlto));
        Assert.Equal("Contrato.pdf", vm.NombreDelDocumento);
        Assert.True(vm.PuedeContinuar);
    }
}
