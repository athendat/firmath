using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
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
}
