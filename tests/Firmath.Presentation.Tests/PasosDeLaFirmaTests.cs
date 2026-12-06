// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Colocar y Confirmar como pasos de un mismo flujo: los dos dicen qué paso son, qué documento se firma y cómo
/// cancelar, para que la franja de pasos fija de Windows los muestre sin volver a montarse.
/// </summary>
public sealed class PasosDeLaFirmaTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task<ColocarViewModel> LlegarAColocarAsync()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf", paginas: 2);
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public void Los_textos_de_la_franja_son_los_del_diseno()
    {
        Assert.Equal("Pasos", TextosDeLosPasos.Pasos);
        Assert.Equal("Abrir", TextosDeLosPasos.Abrir);
        Assert.Equal("Colocar", TextosDeLosPasos.Colocar);
        Assert.Equal("Firmar", TextosDeLosPasos.Firmar);
        Assert.Equal("Cancelar", TextosDeLosPasos.Cancelar);
        Assert.Equal("Abrir, hecho", TextosDeLosPasos.Accesible(TextosDeLosPasos.Abrir, EstadoDePaso.Hecho));
        Assert.Equal("Colocar, paso actual", TextosDeLosPasos.Accesible(TextosDeLosPasos.Colocar, EstadoDePaso.Actual));
        Assert.Equal("Firmar", TextosDeLosPasos.Accesible(TextosDeLosPasos.Firmar, EstadoDePaso.Pendiente));
    }

    [Fact]
    public async Task Colocar_es_el_paso_2_con_el_nombre_del_documento()
    {
        IPasoDeLaFirma paso = await LlegarAColocarAsync();

        Assert.Equal(2, paso.NumeroDePaso);
        Assert.Equal("Contrato.pdf", paso.NombreDelDocumento);
    }

    [Fact]
    public async Task Confirmar_es_el_paso_3_con_el_nombre_del_documento()
    {
        await LlegarAColocarAsync();
        IPasoDeLaFirma paso = await _e.SeguirSinFirmaVisibleAsync();

        Assert.Equal(3, paso.NumeroDePaso);
        Assert.Equal("Contrato.pdf", paso.NombreDelDocumento);
    }

    [Fact]
    public async Task Cancelar_en_Confirmar_vuelve_a_la_Mesa()
    {
        await LlegarAColocarAsync();
        IPasoDeLaFirma paso = await _e.SeguirSinFirmaVisibleAsync();

        await paso.CancelarCommand.ExecuteAsync(null);

        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
    }
}
