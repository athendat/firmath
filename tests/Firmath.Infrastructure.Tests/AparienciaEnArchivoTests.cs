// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Infrastructure.Firma;
using Firmath.Pruebas.Comun;

namespace Firmath.Infrastructure.Tests;

/// <summary>S1: guardar y recuperar la apariencia con el caso de uso y el archivo reales.</summary>
public sealed class AparienciaEnArchivoTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private CrearApariencia CasoDeUso() => new(new AparienciaEnArchivo(_entorno.Ruta("datos/apariencia.json")));

    [Fact]
    public void Sin_nada_guardado_no_hay_apariencia()
    {
        Assert.Null(CasoDeUso().Actual());
    }

    [Fact]
    public void El_trazo_y_las_opciones_se_recuperan_en_otra_sesion()
    {
        var logo = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 9 };
        var opciones = new OpcionesDeApariencia(true, false, true, true, true, "La Habana", "Conforme");
        var original = new Apariencia(
            TipoDeApariencia.Trazo, [[new(1.5, 2.5), new(3, 4)], [new(10, 20)]], 400, 240, string.Empty,
            EstiloDeLetra.Caveat, null, opciones, logo, [1, 2, 3, 4]);

        Assert.Null(CasoDeUso().Ejecutar(original));
        var recuperada = CasoDeUso().Actual()!;

        Assert.Equal(TipoDeApariencia.Trazo, recuperada.Tipo);
        Assert.Equal(2, recuperada.Trazos.Count);
        Assert.Equal(new PuntoDeTrazo(1.5, 2.5), recuperada.Trazos[0][0]);
        Assert.Equal(new PuntoDeTrazo(10, 20), recuperada.Trazos[1][0]);
        Assert.Equal((400d, 240d), (recuperada.AnchoDelLienzo, recuperada.AltoDelLienzo));
        Assert.Equal(opciones, recuperada.Opciones);
        Assert.Equal(logo, recuperada.Logo);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, recuperada.Png);
    }

    [Fact]
    public void El_texto_con_su_estilo_se_recupera()
    {
        var original = new Apariencia(
            TipoDeApariencia.Texto, [], 0, 0, "María Pérez", EstiloDeLetra.ReenieBeanie, null,
            OpcionesDeApariencia.PorDefecto, null, [7]);

        CasoDeUso().Ejecutar(original);
        var recuperada = CasoDeUso().Actual()!;

        Assert.Equal(TipoDeApariencia.Texto, recuperada.Tipo);
        Assert.Equal("María Pérez", recuperada.Texto);
        Assert.Equal(EstiloDeLetra.ReenieBeanie, recuperada.Estilo);
    }

    [Fact]
    public void La_imagen_se_recupera_y_guardar_de_nuevo_sustituye_la_anterior()
    {
        var imagen = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 5, 6 };
        var primera = new Apariencia(
            TipoDeApariencia.Imagen, [], 0, 0, string.Empty, EstiloDeLetra.Caveat, imagen,
            OpcionesDeApariencia.PorDefecto, null, [1]);
        CasoDeUso().Ejecutar(primera);
        CasoDeUso().Ejecutar(primera with { Tipo = TipoDeApariencia.Texto, Texto = "Ana" });

        var recuperada = CasoDeUso().Actual()!;

        Assert.Equal(TipoDeApariencia.Texto, recuperada.Tipo);
        Assert.Equal(imagen, recuperada.Imagen);
    }

    [Fact]
    public void Un_archivo_corrupto_se_trata_como_si_no_hubiera_apariencia()
    {
        var ruta = _entorno.Ruta("datos/apariencia.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, "{ esto no es json");

        Assert.Null(CasoDeUso().Actual());
    }
}
