// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Ajustes en la costura S3: el ViewModel con el almacén de ajustes en memoria, el tema simulado y el
/// Core real. Los valores esperados vienen del ticket y del diseño, no del código de producción.
/// </summary>
public sealed class AjustesViewModelTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public void Sin_ajustes_guardados_se_usan_los_valores_por_defecto()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal(_e.Carpeta, ajustes.Carpeta);
        Assert.Equal("_firmado", ajustes.Sufijo);
        Assert.True(ajustes.RecordarColocacion);
        Assert.False(ajustes.AnadirSelloDeTiempo);
        Assert.Equal(string.Empty, ajustes.DireccionDelSello);
    }

    [Theory]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(IOException))]
    public void Con_el_archivo_de_ajustes_ilegible_Ajustes_muestra_los_predeterminados(Type errorDeLectura)
    {
        _e.AlmacenAjustes.ErrorAlCargar = (Exception)Activator.CreateInstance(errorDeLectura, "No se puede leer ajustes.")!;

        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal(_e.Carpeta, ajustes.Carpeta);
        Assert.Equal("_firmado", ajustes.Sufijo);
        Assert.Equal(Tema.Sistema, ajustes.Tema);
        Assert.True(ajustes.RecordarColocacion);
        Assert.False(ajustes.AnadirSelloDeTiempo);
        Assert.Equal(string.Empty, ajustes.DireccionDelSello);
    }

    [Fact]
    public void Con_el_archivo_ilegible_al_guardar_un_ajuste_se_ve_Sin_permiso_para_guardar()
    {
        _e.AlmacenAjustes.ErrorAlCargar = new UnauthorizedAccessException("No se puede leer ajustes.");
        _e.AlmacenAjustes.FallaAlGuardar = true;
        var ajustes = _e.Crear<AjustesViewModel>();

        ajustes.RecordarColocacion = false;

        Assert.True(ajustes.HayError);
        Assert.Equal("Sin permiso para guardar", ajustes.ErrorPalabra);
        Assert.True(ajustes.RecordarColocacion);
    }

    [Fact]
    public void Con_el_archivo_ilegible_cambiar_un_ajuste_no_sobrescribe_el_archivo_y_muestra_Sin_permiso_para_guardar()
    {
        // Lectura bloqueada pero escritura posible: sin este control, Guardar escribiría los predeterminados más el cambio.
        _e.AlmacenAjustes.ErrorAlCargar = new IOException("El archivo está bloqueado.");
        var ajustes = _e.Crear<AjustesViewModel>();

        ajustes.Tema = Tema.Oscuro;

        Assert.Equal(0, _e.AlmacenAjustes.Intentos);
        Assert.True(ajustes.HayError);
        Assert.Equal("Sin permiso para guardar", ajustes.ErrorPalabra);
        Assert.Equal(Tema.Sistema, ajustes.Tema);
        Assert.Empty(_e.ServicioDeTema.Aplicados);
    }

    [Fact]
    public void Ajustes_no_ofrece_la_comprobacion_de_certificados_en_linea_en_la_1_0()
    {
        var propiedades = typeof(AjustesViewModel).GetProperties().Select(p => p.Name).ToList();

        Assert.DoesNotContain("ComprobarEnLinea", propiedades);
        Assert.DoesNotContain("ComprobarEtiqueta", propiedades);
        Assert.DoesNotContain("ComprobarAyuda", propiedades);
    }

    [Fact]
    public void El_tema_predeterminado_es_Sistema()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal(Tema.Sistema, ajustes.Tema);
    }

    [Theory]
    [InlineData(Tema.Claro)]
    [InlineData(Tema.Oscuro)]
    [InlineData(Tema.Sistema)]
    public void Elegir_un_tema_lo_guarda_y_lo_aplica_una_vez(Tema elegido)
    {
        // Se parte de otro tema: elegir el que ya está guardado no es un cambio (ver Volver_a_elegir_el_tema_ya_guardado...).
        var ajustes = _e.Crear<AjustesViewModel>();
        var previo = elegido == Tema.Claro ? Tema.Oscuro : Tema.Claro;
        ajustes.Tema = previo;

        ajustes.Tema = elegido;

        Assert.Equal(elegido, _e.Crear<AjustesViewModel>().Tema);
        Assert.Equal([previo, elegido], _e.ServicioDeTema.Aplicados);
    }

    [Fact]
    public void Si_no_se_puede_guardar_el_tema_se_ve_el_error_y_queda_aplicado_el_guardado()
    {
        var ajustes = _e.Crear<AjustesViewModel>();
        ajustes.Tema = Tema.Claro;
        _e.AlmacenAjustes.FallaAlGuardar = true;

        ajustes.Tema = Tema.Oscuro;

        Assert.True(ajustes.HayError);
        Assert.Equal("Sin permiso para guardar", ajustes.ErrorPalabra);
        Assert.Equal(Tema.Claro, ajustes.Tema);
        Assert.True(ajustes.EsClaro);
        Assert.False(ajustes.EsOscuro);
        Assert.Equal(Tema.Claro, _e.Crear<AjustesViewModel>().Tema);
        Assert.Equal([Tema.Claro], _e.ServicioDeTema.Aplicados);
    }

    [Fact]
    public void Volver_a_elegir_el_tema_ya_guardado_no_guarda_ni_aplica_nada()
    {
        var ajustes = _e.Crear<AjustesViewModel>();
        ajustes.Tema = Tema.Claro;

        ajustes.Tema = Tema.Claro;
        ajustes.EsClaro = true;

        Assert.Equal(1, _e.AlmacenAjustes.Intentos);
        Assert.Equal([Tema.Claro], _e.ServicioDeTema.Aplicados);
    }

    [Fact]
    public void Tras_un_error_al_guardar_volver_a_marcar_el_tema_guardado_no_guarda_otra_vez_ni_quita_el_error()
    {
        // Así lo escribe el enlace de las opciones al revertir la pantalla: EsClaro = true con Claro guardado.
        var ajustes = _e.Crear<AjustesViewModel>();
        ajustes.Tema = Tema.Claro;
        _e.AlmacenAjustes.FallaAlGuardar = true;
        ajustes.Tema = Tema.Oscuro;
        _e.AlmacenAjustes.FallaAlGuardar = false;

        ajustes.EsClaro = true;

        Assert.True(ajustes.HayError);
        Assert.Equal(2, _e.AlmacenAjustes.Intentos);
        Assert.Equal([Tema.Claro], _e.ServicioDeTema.Aplicados);
        Assert.Equal(Tema.Claro, _e.Crear<AjustesViewModel>().Tema);
    }

    [Fact]
    public void Las_opciones_de_tema_son_Claro_Oscuro_y_Sistema_y_no_hay_Como_Windows_ni_Del_sistema()
    {
        // La 1.0 de Windows ofrece tres temas (#53): ni «Como Windows» ni «Del sistema», que eran de la versión anterior.
        var ajustes = _e.Crear<AjustesViewModel>();
        var miembros = typeof(AjustesViewModel).GetMembers().Select(m => m.Name).ToList();

        Assert.DoesNotContain(miembros, n => n.Contains("ComoWindows") || n.Contains("DelSistema"));
        Assert.Equal("Tema", ajustes.TemaEtiqueta);
        Assert.Equal("Claro", ajustes.ClaroTexto);
        Assert.Equal("Oscuro", ajustes.OscuroTexto);
        Assert.Equal("Sistema", ajustes.SistemaTexto);
    }

    [Fact]
    public void Los_cambios_se_mantienen_al_abrir_de_nuevo_la_pantalla()
    {
        var antes = _e.Crear<AjustesViewModel>();
        antes.Sufijo = "_v2";
        antes.RecordarColocacion = false;
        antes.AnadirSelloDeTiempo = false;
        antes.DireccionDelSello = "https://tsa.ejemplo.cu";

        var despues = _e.Crear<AjustesViewModel>();

        Assert.Equal("_v2", despues.Sufijo);
        Assert.False(despues.RecordarColocacion);
        Assert.False(despues.AnadirSelloDeTiempo);
        Assert.Equal("https://tsa.ejemplo.cu", despues.DireccionDelSello);
    }

    [Fact]
    public void El_ejemplo_del_nombre_se_actualiza_con_el_sufijo()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal("Contrato.pdf → Contrato_firmado.pdf", ajustes.Ejemplo);

        ajustes.Sufijo = "_v2";

        Assert.Equal("Contrato.pdf → Contrato_v2.pdf", ajustes.Ejemplo);
    }

    [Fact]
    public async Task El_sufijo_guardado_es_el_que_propone_Guardar_como()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Crear<AjustesViewModel>().Sufijo = "_v2";
        var pdf = _e.Entorno.Pdf("Contrato.pdf");

        await _e.Mesa.AbrirPdfAsync(pdf);

        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        Assert.Equal("Contrato_v2.pdf", confirmar.NombreDelFirmado);
    }

    [Fact]
    public async Task La_carpeta_guardada_es_la_que_usa_Confirmar()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        var otra = _e.Entorno.Ruta("OtraCarpeta");
        _e.Picker.Carpeta = otra;
        await _e.Crear<AjustesViewModel>().ElegirCarpetaCommand.ExecuteAsync(null);
        var pdf = _e.Entorno.Pdf("Contrato.pdf");

        await _e.Mesa.AbrirPdfAsync(pdf);

        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        Assert.Equal(otra, confirmar.CarpetaAmigable);
    }

    [Fact]
    public void Un_error_al_guardar_se_muestra_en_la_propia_pantalla()
    {
        var ajustes = _e.Crear<AjustesViewModel>();
        _e.AlmacenAjustes.FallaAlGuardar = true;

        ajustes.RecordarColocacion = false;

        Assert.True(ajustes.HayError);
        Assert.Equal("Sin permiso para guardar", ajustes.ErrorPalabra);
        Assert.Equal("Elegir carpeta", ajustes.ErrorSalida);
        Assert.True(_e.Crear<AjustesViewModel>().RecordarColocacion);
    }

    [Fact]
    public void Los_textos_son_los_del_diseno_mas_los_aprobados()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal("Ajustes", ajustes.Titulo);
        Assert.Equal("Volver a Firmar", ajustes.VolverTexto);
        Assert.Equal("Carpeta de los documentos firmados", ajustes.CarpetaEtiqueta);
        Assert.Equal("Cambiar", ajustes.CambiarTexto);
        Assert.Equal("Añadir al nombre del archivo", ajustes.SufijoEtiqueta);
        Assert.Equal("Recordar dónde coloco la firma", ajustes.RecordarEtiqueta);
        Assert.Equal("Añadir sello de tiempo", ajustes.SelloEtiqueta);
        Assert.Equal("Pide la hora exacta a un servicio de sellado. Solo se envía una huella del documento; el documento nunca sale de tu PC.", ajustes.SelloAyuda);
        Assert.Equal("Dirección del servicio de sellado", ajustes.DireccionEtiqueta);
        Assert.Equal("Editar mi firma", ajustes.EditarFirmaTexto);
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)? desarrollada por$", ajustes.PieVersion);
        Assert.Equal("FIRMATH", ajustes.PieMarca);
    }

    [Fact]
    public void El_pie_muestra_la_version_que_da_la_plataforma()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal("2.4.7 desarrollada por", ajustes.PieVersion);
    }

    [Fact]
    public async Task El_enlace_del_pie_abre_athendat()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        await ajustes.AbrirAthendatCommand.ExecuteAsync(null);

        Assert.Equal([new Uri("https://athendat.cu")], _e.Enlaces.Abiertos);
    }

    [Fact]
    public void El_sufijo_no_admite_caracteres_que_no_valen_en_un_nombre_de_archivo()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        ajustes.Sufijo = "_v2/:*";

        Assert.Equal("_v2", ajustes.Sufijo);
    }
}
