// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Recientes;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Los ajustes y los recientes sobreviven al cierre de la app (en Android, lo que antes se perdía en cada arranque):
/// otra instancia del almacén sobre el mismo archivo ve lo guardado.
/// </summary>
public sealed class AlmacenesEnArchivoTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    [Fact]
    public void Los_ajustes_guardados_se_leen_al_reabrir_la_app()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        var elegidos = new AjustesDeUsuario("Archivos › FIRMATH › Firmados", "_v2", RecordarColocacion: false, AnadirSelloDeTiempo: false, DireccionDelSello: "https://tsa.ejemplo.test");
        new ArchivoDeAjustes(ruta).Guardar(elegidos);

        var despues = new ArchivoDeAjustes(ruta).Cargar("otra");

        Assert.Equal(elegidos, despues);
    }

    [Fact]
    public void Sin_ajustes_guardados_el_tema_es_Sistema()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");

        Assert.Equal(Tema.Sistema, new ArchivoDeAjustes(ruta).Cargar("carpeta").Tema);
    }

    [Fact]
    public void Un_archivo_sin_el_campo_del_sello_de_tiempo_carga_el_sello_apagado()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, """{ "CarpetaDeFirmados": "carpeta", "RecordarColocacion": true }""");

        Assert.False(new ArchivoDeAjustes(ruta).Cargar("otra").AnadirSelloDeTiempo);
    }

    [Fact]
    public void Un_archivo_con_el_sello_de_tiempo_encendido_lo_conserva_sin_migrarlo()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, """{ "CarpetaDeFirmados": "carpeta", "AnadirSelloDeTiempo": true }""");

        Assert.True(new ArchivoDeAjustes(ruta).Cargar("otra").AnadirSelloDeTiempo);
    }

    [Fact]
    public void Un_archivo_antiguo_con_comprobar_en_linea_activado_no_lo_reactiva_y_al_guardarse_la_clave_desaparece()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, """{ "CarpetaDeFirmados": "carpeta", "RecordarColocacion": true, "ComprobarEnLinea": true }""");

        var cargados = new ArchivoDeAjustes(ruta).Cargar("carpeta");
        new ArchivoDeAjustes(ruta).Guardar(cargados);

        Assert.DoesNotContain("ComprobarEnLinea", File.ReadAllText(ruta));
        Assert.Equal("carpeta", new ArchivoDeAjustes(ruta).Cargar("otra").CarpetaDeFirmados);
    }

    [Theory]
    [InlineData(Tema.Claro)]
    [InlineData(Tema.Oscuro)]
    [InlineData(Tema.Sistema)]
    public void Cada_tema_se_guarda_por_su_nombre_y_se_lee_al_reabrir_la_app(Tema tema)
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        new ArchivoDeAjustes(ruta).Guardar(AjustesDeUsuario.Predeterminados("carpeta") with { Tema = tema });

        using var json = JsonDocument.Parse(File.ReadAllText(ruta));
        Assert.Equal(tema.ToString(), json.RootElement.GetProperty("Tema").GetString());
        Assert.Equal(tema, new ArchivoDeAjustes(ruta).Cargar("otra").Tema);
    }

    [Theory]
    [InlineData("\"Claro\"", Tema.Claro)]
    [InlineData("\"Oscuro\"", Tema.Oscuro)]
    public void Claro_y_Oscuro_escritos_a_mano_se_respetan(string valorJson, Tema esperado)
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "{ \"Tema\": " + valorJson + " }");

        Assert.Equal(esperado, new ArchivoDeAjustes(ruta).Cargar("otra").Tema);
    }

    [Theory]
    [InlineData("\"ComoWindows\"")]
    [InlineData("\"DelSistema\"")]
    [InlineData("\"valor desconocido\"")]
    [InlineData("5")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("[\"Claro\"]")]
    public void Un_tema_que_no_es_Claro_ni_Oscuro_se_lee_como_Sistema_sin_fallar(string valorJson)
    {
        // Los valores de versiones anteriores («ComoWindows», «DelSistema») y los que no son texto no tiran el resto del archivo.
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "{ \"CarpetaDeFirmados\": \"carpeta\", \"SufijoDelFirmado\": \"_v2\", \"Tema\": " + valorJson + " }");

        var cargados = new ArchivoDeAjustes(ruta).Cargar("otra");

        Assert.Equal(Tema.Sistema, cargados.Tema);
        Assert.Equal("carpeta", cargados.CarpetaDeFirmados);
        Assert.Equal("_v2", cargados.SufijoDelFirmado);
    }

    [Fact]
    public void Un_archivo_sin_la_clave_Tema_se_lee_como_Sistema()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "{ \"CarpetaDeFirmados\": \"carpeta\" }");

        Assert.Equal(Tema.Sistema, new ArchivoDeAjustes(ruta).Cargar("otra").Tema);
    }

    [Fact]
    public void Sin_archivo_o_con_el_archivo_danado_se_usan_los_valores_de_la_primera_vez()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        var predeterminados = AjustesDeUsuario.Predeterminados("carpeta");
        Assert.Equal(predeterminados, new ArchivoDeAjustes(ruta).Cargar("carpeta"));

        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "{ esto no es json");

        Assert.Equal(predeterminados, new ArchivoDeAjustes(ruta).Cargar("carpeta"));
    }

    [Fact]
    public void Los_recientes_guardados_se_leen_al_reabrir_la_app_con_su_URI_y_sus_datos()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "recientes.json");
        var fecha = new DateTimeOffset(2026, 11, 3, 15, 20, 0, TimeSpan.FromHours(-5));
        IReadOnlyList<RecienteDeFirmado> lista =
        [
            new("content://media/external/file/7", "Contrato_firmado.pdf", 3, fecha),
            new("content://media/external/file/5", "Acta_firmado.pdf", null, fecha.AddDays(-1)),
        ];
        new ArchivoDeRecientes(ruta).Guardar(lista);

        var despues = new ArchivoDeRecientes(ruta).Leer();

        Assert.Equal(lista, despues);
    }

    [Fact]
    public void Sin_archivo_o_con_el_archivo_danado_no_hay_recientes()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "recientes.json");
        Assert.Empty(new ArchivoDeRecientes(ruta).Leer());

        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "[ roto");

        Assert.Empty(new ArchivoDeRecientes(ruta).Leer());
    }
}
