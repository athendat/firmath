// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Colocar;

namespace Firmath.Presentation.Tests;

/// <summary>S3: el zoom y el desplazamiento de la hoja en Colocar del teléfono (pellizcar y arrastrar con los dedos).</summary>
public sealed class VisorDeColocarTests
{
    private static VisorDeColocar Visor(double paginaAncho = 612, double paginaAlto = 792, double vistaAncho = 360, double vistaAlto = 500)
    {
        var visor = new VisorDeColocar();
        visor.Ajustar(paginaAncho, paginaAlto, vistaAncho, vistaAlto);
        return visor;
    }

    [Fact]
    public void Al_empezar_la_pagina_entera_cabe_centrada_en_la_vista()
    {
        var visor = Visor();

        // 360 / 612 = 0,588 dp por punto: la página mide 360 × 466,4 y sobra espacio arriba y abajo.
        Assert.Equal(360d / 612, visor.Escala, 6);
        Assert.Equal(1, visor.Zoom);
        Assert.Equal(0, visor.OrigenX, 6);
        Assert.Equal((500 - (792 * 360d / 612)) / 2, visor.OrigenY, 6);
    }

    [Fact]
    public void Un_toque_en_la_vista_se_convierte_a_puntos_de_la_pagina_y_vuelta()
    {
        var visor = Visor();

        var (x, y) = visor.APagina(180, visor.OrigenY + (396 * visor.Escala));
        Assert.Equal(306, x, 6);
        Assert.Equal(396, y, 6);

        var (px, py) = visor.APantalla(306, 396);
        Assert.Equal(180, px, 6);
        Assert.Equal(visor.OrigenY + (396 * visor.Escala), py, 6);
    }

    [Fact]
    public void Pellizcar_amplia_sin_mover_el_punto_que_hay_bajo_los_dedos()
    {
        var visor = Visor();
        var (antesX, antesY) = visor.APagina(250, 300);

        visor.Pellizcar(2, 250, 300);

        Assert.Equal(2, visor.Zoom, 6);
        var (despuesX, despuesY) = visor.APagina(250, 300);
        Assert.Equal(antesX, despuesX, 6);
        Assert.Equal(antesY, despuesY, 6);
    }

    [Fact]
    public void El_zoom_va_de_1_a_4()
    {
        var visor = Visor();

        visor.Pellizcar(10, 180, 250);
        Assert.Equal(VisorDeColocar.ZoomMaximo, visor.Zoom, 6);

        visor.Pellizcar(0.001, 180, 250);
        Assert.Equal(1, visor.Zoom, 6);
        Assert.Equal(0, visor.OrigenX, 6);
    }

    [Fact]
    public void Sin_ampliar_no_se_puede_desplazar_la_pagina()
    {
        var visor = Visor();
        var origenY = visor.OrigenY;

        visor.Desplazar(40, -40);

        Assert.Equal(0, visor.OrigenX, 6);
        Assert.Equal(origenY, visor.OrigenY, 6);
    }

    [Fact]
    public void Ampliada_se_desplaza_pero_sin_dejar_vacio_dentro_de_la_vista()
    {
        var visor = Visor();
        visor.Pellizcar(2, 180, 250);

        visor.Desplazar(10_000, 10_000);
        Assert.Equal(0, visor.OrigenX, 6);
        Assert.Equal(0, visor.OrigenY, 6);

        visor.Desplazar(-10_000, -10_000);
        // La página ampliada mide 720 × 932,8: el borde derecho y el inferior se quedan pegados a la vista.
        Assert.Equal(360 - 720, visor.OrigenX, 6);
        Assert.Equal(500 - (792 * 360d / 612 * 2), visor.OrigenY, 6);
    }

    [Fact]
    public void Cambiar_de_pagina_vuelve_a_ajustarla_sin_zoom()
    {
        var visor = Visor();
        visor.Pellizcar(3, 100, 100);

        visor.Ajustar(842, 595, 360, 500);

        Assert.Equal(1, visor.Zoom);
        Assert.Equal(360d / 842, visor.Escala, 6);
    }
}
