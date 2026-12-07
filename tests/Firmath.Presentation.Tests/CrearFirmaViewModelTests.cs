// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>S3: Crear mi firma con un generador de PNG simulado.</summary>
public sealed class CrearFirmaViewModelTests : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

    private readonly Escenario _e = new(primeraVez: true);

    public void Dispose() => _e.Dispose();

    private async Task<CrearFirmaViewModel> LlegarAsync()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.NavigateTo<Importar.ImportarCertificadoViewModel>();
        var importar = (Importar.ImportarCertificadoViewModel)_e.Navegacion.Visible!;
        await importar.AbrirArchivoAsync(_e.Certificado()); // el de María Pérez Díaz
        importar.Contrasena = Pruebas.Comun.CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null); // termina en Crear mi firma
        return Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
    }

    private static async Task DibujarAsync(CrearFirmaViewModel vm)
    {
        vm.IniciarTrazo(10, 20);
        vm.AgregarPunto(30, 40);
        await vm.TerminarTrazoAsync();
    }

    private string Imagen(string nombre, byte[] bytes)
    {
        var ruta = _e.Entorno.Ruta(nombre);
        File.WriteAllBytes(ruta, bytes);
        return ruta;
    }

    [Fact]
    public async Task Usa_los_textos_exactos_del_diseno()
    {
        var vm = await LlegarAsync();

        Assert.Equal("Crea tu firma", vm.Titulo);
        Assert.Equal("Así se verá en la página. La validez la pone tu certificado al firmar.", vm.Indicacion);
        Assert.Equal("Cómo creas la firma", vm.PestanasAccesible);
        Assert.Equal(["Dibujar", "Escribir", "Imagen"], [vm.DibujarTexto, vm.EscribirTexto, vm.ImagenTexto]);
        Assert.Equal("Lienzo para dibujar tu firma", vm.LienzoAccesible);
        Assert.Equal("Dibuja tu firma aquí con el ratón o el lápiz", vm.LienzoVacio);
        Assert.Equal("Firma como lo harías en papel. Puedes repetirla las veces que quieras.", vm.LienzoAyuda);
        Assert.Equal("Borrar", vm.BorrarTexto);
        Assert.Equal("Tu nombre", vm.NombreEtiqueta);
        Assert.Equal("Estilo de letra", vm.EstiloDeLetraAccesible);
        Assert.Equal(["Caveat", "Nothing You Could Do", "Reenie Beanie"], [vm.NombreCaveat, vm.NombreNothingYouCouldDo, vm.NombreReenieBeanie]);
        Assert.Equal("Arrastra una foto o escaneo de tu firma", vm.ImagenZona);
        Assert.Equal("PNG o JPG · mejor sobre papel blanco", vm.ImagenFormatos);
        Assert.Equal("Una imagen no es una firma digital. FIRMATH siempre añade la firma con tu certificado.", vm.ImagenAviso);
        Assert.Equal("Vista previa", vm.VistaPreviaTitulo);
        Assert.Equal("Tu trazo", vm.TuTrazo);
        Assert.Equal("Acompaña tu firma con", vm.AcompanaTitulo);
        Assert.Equal(
            ["Nombre", "Fecha y hora", "Motivo", "Lugar", "Logo"],
            [vm.OpcionNombreTexto, vm.OpcionFechaTexto, vm.OpcionMotivoTexto, vm.OpcionLugarTexto, vm.OpcionLogoTexto]);
        Assert.Equal(["Del reloj del equipo", "Ej.: Conforme", "La Habana"], [vm.AyudaFecha, vm.AyudaMotivo, vm.AyudaLugar]);
        Assert.Equal("Atrás", vm.AtrasTexto);
        Assert.Equal("Guardar firma", vm.GuardarTexto);
    }

    [Fact]
    public async Task Empieza_en_Dibujar_con_todas_las_opciones_apagadas_y_sin_nada_que_guardar()
    {
        var vm = await LlegarAsync();

        Assert.True(vm.EsDibujar);
        Assert.Equal(
            [false, false, false, false, false],
            [vm.OpcionNombre, vm.OpcionFecha, vm.OpcionMotivo, vm.OpcionLugar, vm.OpcionLogo]);
        Assert.False(vm.HayTrazo);
        Assert.False(vm.GuardarCommand.CanExecute(null));
        Assert.Null(vm.VistaPrevia);
        Assert.True(vm.MuestraVistaPreviaVacia);
        Assert.Equal("María Pérez Díaz", vm.AyudaNombre);
    }

    [Fact]
    public async Task Al_dibujar_la_vista_previa_se_pide_al_generador_con_el_trazo()
    {
        var vm = await LlegarAsync();

        await DibujarAsync(vm);

        Assert.True(vm.HayTrazo);
        Assert.True(vm.GuardarCommand.CanExecute(null));
        Assert.True(vm.HayVistaPrevia);
        Assert.Equal(TipoDeApariencia.Trazo, _e.Renderizador.Ultima.Tipo);
        Assert.Equal([new PuntoDeTrazo(10, 20), new PuntoDeTrazo(30, 40)], _e.Renderizador.Ultima.Trazos[0]);
        Assert.Equal((480d, 240d), (_e.Renderizador.Ultima.AnchoDelLienzo, _e.Renderizador.Ultima.AltoDelLienzo));
    }

    [Fact]
    public async Task Borrar_deja_el_lienzo_vacio_y_quita_la_vista_previa()
    {
        var vm = await LlegarAsync();
        await DibujarAsync(vm);

        await vm.BorrarCommand.ExecuteAsync(null);

        Assert.False(vm.HayTrazo);
        Assert.Empty(vm.Trazos);
        Assert.Null(vm.VistaPrevia);
        Assert.False(vm.GuardarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Con_ninguna_opcion_marcada_la_peticion_no_lleva_lineas_ni_Firmado_digitalmente()
    {
        var vm = await LlegarAsync();

        await DibujarAsync(vm);
        await vm.VistaPreviaPendiente;

        Assert.Empty(vm.Lineas);
        Assert.Empty(_e.Renderizador.Ultima.Lineas);
        Assert.True(vm.HayVistaPrevia);
    }

    [Fact]
    public async Task Solo_el_logo_se_pide_al_generador_sin_lineas()
    {
        _e.Imagenes.Imagen = Imagen("logo.png", Png);
        var vm = await LlegarAsync();
        await DibujarAsync(vm);

        vm.OpcionLogo = true;
        await vm.LogoPendiente;
        await vm.VistaPreviaPendiente;

        Assert.Equal(Png, _e.Renderizador.Ultima.Logo);
        Assert.Empty(_e.Renderizador.Ultima.Lineas);
    }

    [Fact]
    public async Task Las_lineas_de_la_vista_previa_siguen_las_opciones_marcadas()
    {
        var vm = await LlegarAsync();
        // Las 18:24 en la hora del equipo: la apariencia muestra la hora local (#100).
        _e.Reloj.Ahora = new DateTimeOffset(
            2026, 11, 10, 18, 24, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 11, 10, 18, 24, 0)));
        await DibujarAsync(vm);

        // Nombre, fecha y lugar marcados; el lugar sin escribir todavía no añade línea.
        vm.OpcionNombre = true;
        vm.OpcionFecha = true;
        vm.OpcionLugar = true;
        await vm.VistaPreviaPendiente;
        Assert.Equal(["Firmado digitalmente", "por María Pérez Díaz", "10/11/2026 18:24"], vm.Lineas);

        vm.Lugar = "La Habana";
        vm.OpcionMotivo = true;
        vm.Motivo = "Conforme";
        await vm.VistaPreviaPendiente;
        Assert.Equal(
            ["Firmado digitalmente", "por María Pérez Díaz", "10/11/2026 18:24", "Motivo: Conforme", "La Habana"],
            vm.Lineas);
        Assert.Equal(vm.Lineas, _e.Renderizador.Ultima.Lineas);

        vm.OpcionNombre = false;
        vm.OpcionFecha = false;
        vm.OpcionMotivo = false;
        vm.OpcionLugar = false;
        await vm.VistaPreviaPendiente;
        Assert.Empty(vm.Lineas);
        Assert.Empty(_e.Renderizador.Ultima.Lineas);
    }

    [Fact]
    public async Task Escribir_el_nombre_con_un_estilo_de_letra_genera_la_vista_previa_con_ese_texto()
    {
        var vm = await LlegarAsync();

        vm.EsEscribir = true;
        Assert.Equal("María Pérez Díaz", vm.Nombre); // propuesto desde el certificado
        vm.EsReenieBeanie = true;
        await vm.VistaPreviaPendiente;

        Assert.True(vm.EsEscribir);
        Assert.False(vm.EsDibujar);
        Assert.True(vm.GuardarCommand.CanExecute(null));
        Assert.Equal(TipoDeApariencia.Texto, _e.Renderizador.Ultima.Tipo);
        Assert.Equal("María Pérez Díaz", _e.Renderizador.Ultima.Texto);
        Assert.Equal(EstiloDeLetra.ReenieBeanie, _e.Renderizador.Ultima.Estilo);

        vm.Nombre = "  ";
        Assert.False(vm.GuardarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Elegir_una_imagen_la_usa_y_recuerda_que_no_es_una_firma_digital()
    {
        _e.Imagenes.Imagen = Imagen("firma.png", Png);
        var vm = await LlegarAsync();
        vm.EsImagen = true;
        Assert.False(vm.GuardarCommand.CanExecute(null));

        await vm.ElegirImagenCommand.ExecuteAsync(null);

        Assert.Equal("firma.png", vm.NombreDeLaImagen);
        Assert.True(vm.GuardarCommand.CanExecute(null));
        Assert.Equal(TipoDeApariencia.Imagen, _e.Renderizador.Ultima.Tipo);
        Assert.Equal(Png, _e.Renderizador.Ultima.Imagen);
    }

    [Fact]
    public async Task Una_imagen_que_no_se_puede_leer_se_explica_en_la_pantalla()
    {
        var vm = await LlegarAsync();
        vm.EsImagen = true;

        await vm.AbrirImagenAsync(Imagen("nota.txt", "no es una imagen"u8.ToArray()));

        Assert.True(vm.HayError);
        Assert.Equal("No pudimos leer esta imagen. Elige una foto o un escaneo en PNG o JPG.", vm.Error);
        Assert.False(vm.GuardarCommand.CanExecute(null));

        await vm.AbrirImagenAsync(_e.Entorno.Ruta("no-existe.png"));
        Assert.True(vm.HayError);
    }

    [Fact]
    public async Task Marcar_Logo_pide_un_PNG_y_lo_envia_al_generador()
    {
        _e.Imagenes.Imagen = Imagen("logo.png", Png);
        var vm = await LlegarAsync();
        await DibujarAsync(vm);

        vm.OpcionLogo = true;
        await vm.LogoPendiente;
        await vm.VistaPreviaPendiente;

        Assert.True(vm.OpcionLogo);
        Assert.Equal("logo.png", vm.NombreDelLogo);
        Assert.Equal(Png, _e.Renderizador.Ultima.Logo);
    }

    [Fact]
    public async Task Si_se_cancela_el_selector_del_logo_la_casilla_queda_sin_marcar()
    {
        _e.Imagenes.Imagen = null;
        var vm = await LlegarAsync();

        vm.OpcionLogo = true;
        await vm.LogoPendiente;

        Assert.False(vm.OpcionLogo);
        Assert.False(vm.HayError);
    }

    [Fact]
    public async Task Un_logo_que_no_es_PNG_se_explica_y_deja_la_casilla_sin_marcar()
    {
        _e.Imagenes.Imagen = Imagen("logo.jpg", [0xFF, 0xD8, 0xFF, 0xE0, 1]);
        var vm = await LlegarAsync();

        vm.OpcionLogo = true;
        await vm.LogoPendiente;

        Assert.False(vm.OpcionLogo);
        Assert.Equal("No pudimos usar este logo. Elige una imagen PNG.", vm.Error);
    }

    [Fact]
    public async Task Guardar_genera_el_PNG_guarda_la_apariencia_y_la_primera_vez_lleva_a_la_Mesa()
    {
        var vm = await LlegarAsync();
        await DibujarAsync(vm);
        vm.OpcionNombre = true;
        vm.OpcionFecha = true;
        vm.OpcionLugar = true;
        vm.Lugar = "La Habana";
        var solicitudesAntes = _e.Renderizador.Solicitudes.Count;

        await vm.GuardarCommand.ExecuteAsync(null);

        var guardada = _e.Apariencias.Guardada!;
        Assert.Equal(TipoDeApariencia.Trazo, guardada.Tipo);
        Assert.Equal(new PuntoDeTrazo(30, 40), guardada.Trazos[0][1]);
        Assert.Equal(new OpcionesDeApariencia(true, true, true, false, false, "La Habana", string.Empty), guardada.Opciones);
        Assert.True(_e.Renderizador.Solicitudes.Count > solicitudesAntes); // el PNG final se genera al guardar
        Assert.Equal(4, _e.Renderizador.Ultima.Lineas.Count);
        Assert.Equal("La Habana", _e.Renderizador.Ultima.Lineas[^1]);
        Assert.Equal((byte)_e.Renderizador.Solicitudes.Count, guardada.Png[^1]); // el PNG que devolvió el generador
        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Atras_vuelve_a_Importar()
    {
        var vm = await LlegarAsync();

        await vm.AtrasCommand.ExecuteAsync(null);

        Assert.IsType<Importar.ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Si_el_generador_falla_el_error_sale_en_la_pantalla_y_no_se_guarda_nada()
    {
        var vm = await LlegarAsync();
        await DibujarAsync(vm);
        _e.Renderizador.Falla = true;

        await vm.GuardarCommand.ExecuteAsync(null);

        Assert.Equal("No pudimos preparar tu firma. Vuelve a intentarlo.", vm.Error);
        Assert.Null(_e.Apariencias.Guardada);
        Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Con_una_firma_guardada_Editar_mi_firma_la_carga_y_al_guardar_vuelve_a_donde_estaba()
    {
        using var otro = new Escenario();
        await otro.Navegacion.IniciarAsync();
        await otro.ElegirCertificadoAsync();
        await otro.Navegacion.NavigateTo<Ajustes.AjustesViewModel>();
        var ajustes = Assert.IsType<Ajustes.AjustesViewModel>(otro.Navegacion.Visible);
        await ajustes.EditarFirmaCommand.ExecuteAsync(null); // "Editar mi firma" en Ajustes
        var vm = Assert.IsType<CrearFirmaViewModel>(otro.Navegacion.Visible);

        Assert.False(vm.MuestraEtapa);
        Assert.True(vm.HayTrazo);
        Assert.True(vm.GuardarCommand.CanExecute(null));
        Assert.True(vm.HayVistaPrevia);

        await vm.GuardarCommand.ExecuteAsync(null);

        Assert.Same(ajustes, otro.Navegacion.Visible);
    }
}
