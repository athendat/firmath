// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>
/// <see cref="ExtensionesDeAlmacenDeAjustes.CargarOPredeterminados"/>: un archivo de ajustes ilegible no tumba a quien lo lee;
/// cualquier otro error sí se propaga.
/// </summary>
public sealed class ExtensionesDeAlmacenDeAjustesTests
{
    private const string Carpeta = @"C:\Firmados";

    [Theory]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(IOException))]
    public void Con_el_archivo_ilegible_CargarOPredeterminados_devuelve_los_predeterminados(Type errorDeLectura)
    {
        var almacen = new AlmacenDeAjustesSimulado
        {
            ErrorAlCargar = (Exception)Activator.CreateInstance(errorDeLectura, "No se puede leer ajustes.")!,
        };

        var ajustes = almacen.CargarOPredeterminados(Carpeta);

        Assert.Equal(AjustesDeUsuario.Predeterminados(Carpeta), ajustes);
    }

    [Fact]
    public void TryCargarAjustes_avisa_de_que_la_lectura_fallo_y_da_los_predeterminados()
    {
        var almacen = new AlmacenDeAjustesSimulado
        {
            ErrorAlCargar = new UnauthorizedAccessException("No se puede leer ajustes."),
        };

        var leido = almacen.TryCargarAjustes(Carpeta, out var ajustes);

        Assert.False(leido);
        Assert.Equal(AjustesDeUsuario.Predeterminados(Carpeta), ajustes);
    }

    [Fact]
    public void Otro_error_al_cargar_se_propaga()
    {
        var almacen = new AlmacenDeAjustesSimulado
        {
            ErrorAlCargar = new InvalidOperationException("Fallo inesperado."),
        };

        Assert.Throws<InvalidOperationException>(() => almacen.CargarOPredeterminados(Carpeta));
    }
}
