// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

public sealed class NavegacionTests
{
    private readonly NavegacionSimulada _navegacion = new();

    [Fact]
    public async Task La_app_arranca_en_la_Mesa_y_no_se_puede_volver()
    {
        await _navegacion.IniciarAsync();

        Assert.Equal([typeof(MesaViewModel)], _navegacion.Pila);
        Assert.IsType<MesaViewModel>(_navegacion.Visible);
        Assert.False(_navegacion.PuedeVolver);
    }

    [Fact]
    public async Task Avanzar_por_el_flujo_apila_las_pantallas_y_entrega_el_parametro()
    {
        await _navegacion.IniciarAsync();

        await _navegacion.NavigateTo<ColocarDePrueba>(@"C:\Docs\Contrato.pdf");
        await _navegacion.NavigateTo<ConfirmarDePrueba>();

        Assert.Equal([typeof(MesaViewModel), typeof(ColocarDePrueba), typeof(ConfirmarDePrueba)], _navegacion.Pila);
        Assert.IsType<ConfirmarDePrueba>(_navegacion.Visible);
        Assert.True(_navegacion.PuedeVolver);
        var colocar = await VolverYObtener<ColocarDePrueba>();
        Assert.Equal(@"C:\Docs\Contrato.pdf", colocar.Parametro);
    }

    [Fact]
    public async Task Al_llegar_a_Firmado_la_pila_se_vacia_hasta_la_Mesa_y_volver_lleva_a_ella()
    {
        await _navegacion.IniciarAsync();
        var mesa = _navegacion.Visible;
        await _navegacion.NavigateTo<ColocarDePrueba>();
        await _navegacion.NavigateTo<ConfirmarDePrueba>();

        await _navegacion.NavigateTo<FirmadoDePrueba>();

        Assert.Equal([typeof(MesaViewModel), typeof(FirmadoDePrueba)], _navegacion.Pila);
        Assert.Equal(2, _navegacion.PantallasRetiradas);
        Assert.Same(mesa, await VolverYObtener<MesaViewModel>());
        Assert.False(_navegacion.PuedeVolver);
    }

    [Fact]
    public async Task Volver_a_la_Mesa_retira_todas_las_pantallas_y_conserva_la_Mesa()
    {
        await _navegacion.IniciarAsync();
        var mesa = _navegacion.Visible;
        await _navegacion.NavigateTo<ColocarDePrueba>();
        await _navegacion.NavigateTo<ConfirmarDePrueba>();

        await _navegacion.VolverALaMesaAsync();

        Assert.Equal([typeof(MesaViewModel)], _navegacion.Pila);
        Assert.Same(mesa, _navegacion.Visible);
        Assert.Equal(2, _navegacion.PantallasRetiradas);
    }

    [Fact]
    public async Task Volver_en_la_Mesa_no_hace_nada()
    {
        await _navegacion.IniciarAsync();
        var mesa = _navegacion.Visible;

        await _navegacion.VolverAsync();
        await _navegacion.VolverALaMesaAsync();

        Assert.Equal([typeof(MesaViewModel)], _navegacion.Pila);
        Assert.Same(mesa, _navegacion.Visible);
        Assert.Equal(0, _navegacion.PantallasRetiradas);
    }

    [Fact]
    public async Task Navegar_a_una_pantalla_que_ya_esta_en_la_pila_la_reabre_sin_duplicarla()
    {
        await _navegacion.IniciarAsync();
        await _navegacion.NavigateTo<ColocarDePrueba>("primero.pdf");
        await _navegacion.NavigateTo<ConfirmarDePrueba>();

        await _navegacion.NavigateTo<ColocarDePrueba>("segundo.pdf");

        Assert.Equal([typeof(MesaViewModel), typeof(ColocarDePrueba)], _navegacion.Pila);
        Assert.Equal(2, _navegacion.PantallasRetiradas);
        Assert.Equal("segundo.pdf", Assert.IsType<ColocarDePrueba>(_navegacion.Visible).Parametro);
    }

    [Fact]
    public async Task Navegar_a_la_Mesa_es_volver_a_ella()
    {
        await _navegacion.IniciarAsync();
        var mesa = _navegacion.Visible;
        await _navegacion.NavigateTo<AjustesDePrueba>();

        await _navegacion.NavigateTo<MesaViewModel>();

        Assert.Equal([typeof(MesaViewModel)], _navegacion.Pila);
        Assert.Same(mesa, _navegacion.Visible);
    }

    private async Task<T> VolverYObtener<T>()
    {
        await _navegacion.VolverAsync();
        return Assert.IsType<T>(_navegacion.Visible);
    }
}
