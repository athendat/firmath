// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;

namespace Firmath.Core.Tests;

public sealed class CrearAparienciaTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private sealed class AlmacenEnMemoria : IAparienciaStore
    {
        public Apariencia? Guardada { get; private set; }

        public Apariencia? Cargar() => Guardada;

        public void Guardar(Apariencia apariencia) => Guardada = apariencia;
    }

    private static Apariencia Trazo(OpcionesDeApariencia? opciones = null, byte[]? logo = null, byte[]? png = null) => new(
        TipoDeApariencia.Trazo, [[new(1, 2), new(3, 4)]], 400, 240, string.Empty, EstiloDeLetra.Caveat, null,
        opciones ?? OpcionesDeApariencia.PorDefecto, logo, png ?? Png);

    [Fact]
    public void Una_apariencia_valida_se_guarda_y_se_puede_recuperar()
    {
        var almacen = new AlmacenEnMemoria();
        var caso = new CrearApariencia(almacen);

        Assert.Null(caso.Actual());
        Assert.Null(caso.Ejecutar(Trazo()));

        Assert.NotNull(caso.Actual());
    }

    [Fact]
    public void Sin_trazo_texto_o_imagen_no_se_guarda()
    {
        var almacen = new AlmacenEnMemoria();
        var caso = new CrearApariencia(almacen);

        var vacio = Trazo() with { Trazos = [[]] };
        var sinTexto = Trazo() with { Tipo = TipoDeApariencia.Texto, Texto = "  " };
        var sinImagen = Trazo() with { Tipo = TipoDeApariencia.Imagen, Imagen = null };

        Assert.Equal(ErrorDeApariencia.Vacia, caso.Ejecutar(vacio));
        Assert.Equal(ErrorDeApariencia.Vacia, caso.Ejecutar(sinTexto));
        Assert.Equal(ErrorDeApariencia.Vacia, caso.Ejecutar(sinImagen));
        Assert.Null(almacen.Guardada);
    }

    [Fact]
    public void Una_imagen_que_no_es_png_ni_jpg_se_rechaza()
    {
        var caso = new CrearApariencia(new AlmacenEnMemoria());
        var texto = Trazo() with { Tipo = TipoDeApariencia.Imagen, Imagen = "no soy una imagen"u8.ToArray() };
        var jpg = Trazo() with { Tipo = TipoDeApariencia.Imagen, Imagen = [0xFF, 0xD8, 0xFF, 0xE0] };

        Assert.Equal(ErrorDeApariencia.ImagenNoValida, caso.Ejecutar(texto));
        Assert.Null(caso.Ejecutar(jpg));
    }

    [Fact]
    public void El_logo_pedido_necesita_un_png()
    {
        var caso = new CrearApariencia(new AlmacenEnMemoria());
        var conLogo = OpcionesDeApariencia.PorDefecto with { Logo = true };

        Assert.Equal(ErrorDeApariencia.LogoNoValido, caso.Ejecutar(Trazo(conLogo)));
        Assert.Equal(ErrorDeApariencia.LogoNoValido, caso.Ejecutar(Trazo(conLogo, logo: [1, 2, 3])));
        Assert.Null(caso.Ejecutar(Trazo(conLogo, logo: Png)));
    }

    [Fact]
    public void Sin_el_png_final_no_se_guarda()
    {
        var caso = new CrearApariencia(new AlmacenEnMemoria());

        Assert.Equal(ErrorDeApariencia.SinPng, caso.Ejecutar(Trazo(png: [])));
    }
}
