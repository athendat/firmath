// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Ventana;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>La ventana abre maximizada la primera vez y después como el usuario la dejó (sin depender de WinUI).</summary>
public sealed class EstadoDeVentanaTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private static readonly Rectangulo[] DosMonitores =
    [
        new(0, 0, 1920, 1040),
        new(1920, 0, 1280, 960),
    ];

    [Fact]
    public void Sin_estado_guardado_la_ventana_abre_maximizada()
    {
        var plan = PlanDeVentana.Decidir(null, DosMonitores);

        Assert.True(plan.Maximizada);
        Assert.Null(plan.Rectangulo);
    }

    [Fact]
    public void Con_estado_maximizado_abre_maximizada()
    {
        var plan = PlanDeVentana.Decidir(new EstadoDeVentana(Maximizada: true, null), DosMonitores);

        Assert.True(plan.Maximizada);
    }

    [Fact]
    public void Con_tamano_y_posicion_guardados_la_restaura_igual()
    {
        var guardado = new Rectangulo(2000, 100, 900, 600);

        var plan = PlanDeVentana.Decidir(new EstadoDeVentana(Maximizada: false, guardado), DosMonitores);

        Assert.False(plan.Maximizada);
        Assert.Equal(guardado, plan.Rectangulo);
    }

    [Fact]
    public void Si_el_rectangulo_ya_no_cae_en_ningun_monitor_abre_maximizada()
    {
        // Se desconectó el segundo monitor.
        var guardado = new Rectangulo(2000, 100, 900, 600);

        var plan = PlanDeVentana.Decidir(new EstadoDeVentana(false, guardado), [DosMonitores[0]]);

        Assert.True(plan.Maximizada);
        Assert.Null(plan.Rectangulo);
    }

    [Fact]
    public void Un_estado_sin_rectangulo_y_sin_maximizar_abre_maximizada()
    {
        Assert.True(PlanDeVentana.Decidir(new EstadoDeVentana(false, null), DosMonitores).Maximizada);
    }

    [Fact]
    public void El_estado_de_la_ventana_se_guarda_y_se_lee_al_reabrir()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        var estado = new EstadoDeVentana(false, new Rectangulo(10, 20, 800, 600));
        new ArchivoDeAjustes(ruta).Guardar(AjustesDeUsuario.Predeterminados("c") with { Ventana = estado });

        Assert.Equal(estado, new ArchivoDeAjustes(ruta).Cargar("c").Ventana);
    }

    [Fact]
    public void Los_ajustes_guardados_sin_estado_de_ventana_siguen_leyendose()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, """{ "CarpetaDeFirmados": "carpeta", "SufijoDelFirmado": "_x" }""");

        var ajustes = new ArchivoDeAjustes(ruta).Cargar("carpeta");

        Assert.Null(ajustes.Ventana);
        Assert.Equal("_x", ajustes.SufijoDelFirmado);
    }

    // Monitor 1: escala 1, de 0 a 1920 px. Monitor 2: escala 1,5, de 1920 a 3840 px (origen en 1920).
    private static readonly MonitorEnDip Monitor1 = new(OrigenX: 0, OrigenY: 0, Escala: 1.0);
    private static readonly MonitorEnDip Monitor2 = new(OrigenX: 1920, OrigenY: 0, Escala: 1.5);
    private static readonly Rectangulo AreaPx1 = new(0, 0, 1920, 1040);
    private static readonly Rectangulo AreaPx2 = new(1920, 0, 1920, 1000);

    [Fact]
    public void El_solape_de_dos_rectangulos_da_el_ancho_y_alto_comunes_y_cero_si_no_se_tocan()
    {
        var a = new Rectangulo(0, 0, 200, 100);

        Assert.Equal((50.0, 40.0), a.SolapeCon(new Rectangulo(150, 60, 300, 300)));
        Assert.Equal((0.0, 100.0), a.SolapeCon(new Rectangulo(500, 0, 10, 100)));
        Assert.Equal(2000, MonitorEnDip.Solape(a, new Rectangulo(150, 60, 300, 300)));
    }

    [Fact]
    public void Monitores_de_distinta_escala_no_se_solapan_en_dip()
    {
        var area1 = Monitor1.ADip(AreaPx1);
        var area2 = Monitor2.ADip(AreaPx2);

        Assert.Equal(new Rectangulo(1920, 0, 1280, 1000 / 1.5), area2);
        Assert.Equal(0, MonitorEnDip.Solape(area1, area2));
    }

    [Fact]
    public void Una_ventana_en_el_monitor_2_vuelve_a_los_mismos_pixeles_en_el_monitor_2()
    {
        var enPx = new Rectangulo(2000, 100, 900, 600);
        var monitores = new[]
        {
            (Area: Monitor1.ADip(AreaPx1), Conversion: Monitor1),
            (Area: Monitor2.ADip(AreaPx2), Conversion: Monitor2),
        };
        var guardado = new EstadoDeVentana(Maximizada: false, Monitor2.ADip(enPx));

        var plan = PlanDeVentana.Decidir(guardado, monitores.Select(m => m.Area).ToList());
        var elegido = monitores.MaxBy(m => MonitorEnDip.Solape(m.Area, plan.Rectangulo!));
        var resultado = elegido.Conversion.APixeles(plan.Rectangulo!);

        Assert.False(plan.Maximizada);
        Assert.Equal(Monitor2, elegido.Conversion);
        Assert.Equal(enPx.X, resultado.X, 6);
        Assert.Equal(enPx.Y, resultado.Y, 6);
        Assert.Equal(enPx.Ancho, resultado.Ancho, 6);
        Assert.Equal(enPx.Alto, resultado.Alto, 6);
    }
}
