// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Temas;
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
        Assert.Equal(Tema.Claro, ajustes.TemaElegido);
        Assert.True(ajustes.RecordarColocacion);
        Assert.True(ajustes.AnadirSelloDeTiempo);
        Assert.Equal(string.Empty, ajustes.DireccionDelSello);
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
    public void Ajustes_no_ofrece_el_tema_oscuro_y_solo_hay_Claro_y_Del_sistema()
    {
        var propiedades = typeof(AjustesViewModel).GetProperties().Select(p => p.Name).ToList();
        var comandos = typeof(AjustesViewModel).GetMethods().Select(m => m.Name).ToList();

        Assert.DoesNotContain("EsOscuro", propiedades);
        Assert.DoesNotContain("OscuroTexto", propiedades);
        Assert.DoesNotContain("ElegirOscuro", comandos);
        Assert.Equal(["DelSistema", "Claro"], Enum.GetNames<Tema>());
    }

    [Fact]
    public void Los_cambios_se_mantienen_al_abrir_de_nuevo_la_pantalla()
    {
        var antes = _e.Crear<AjustesViewModel>();
        antes.Sufijo = "_v2";
        antes.RecordarColocacion = false;
        antes.AnadirSelloDeTiempo = false;
        antes.DireccionDelSello = "https://tsa.ejemplo.cu";
        antes.ElegirDelSistemaCommand.Execute(null);

        var despues = _e.Crear<AjustesViewModel>();

        Assert.Equal("_v2", despues.Sufijo);
        Assert.False(despues.RecordarColocacion);
        Assert.False(despues.AnadirSelloDeTiempo);
        Assert.Equal("https://tsa.ejemplo.cu", despues.DireccionDelSello);
        Assert.Equal(Tema.DelSistema, despues.TemaElegido);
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
    public void El_tema_se_aplica_al_momento()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        ajustes.ElegirClaroCommand.Execute(null);

        Assert.Equal(Tema.Claro, _e.Temas.Actual);
        Assert.Equal(Tema.Claro, ajustes.TemaElegido);
    }

    [Fact]
    public void El_tercer_tema_se_puede_elegir_desde_Ajustes()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        ajustes.ElegirDelSistemaCommand.Execute(null);

        Assert.Equal(Tema.DelSistema, _e.Temas.Actual);
        Assert.Equal(Tema.DelSistema, ajustes.TemaElegido);
        Assert.True(ajustes.EsDelSistema);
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
    public void El_tercer_tema_de_Android_se_llama_Del_sistema_y_Windows_sigue_como_Como_Windows()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal("Del sistema", ajustes.TemaDelSistemaAndroidTexto);
        Assert.Equal("Como Windows", ajustes.ComoWindowsTexto);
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
        Assert.Equal("Tema", ajustes.TemaEtiqueta);
        Assert.Equal("Claro", ajustes.ClaroTexto);
        Assert.Equal("Como Windows", ajustes.ComoWindowsTexto);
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
