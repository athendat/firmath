// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Presentation.Verificar;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>S3: "Firmados hace poco" en la Mesa, con Core, criptografía y motor reales.</summary>
public sealed class RecientesTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    /// <summary>Una hora local, para que la fecha que se muestra no dependa de la zona horaria de la prueba.</summary>
    private static DateTimeOffset Local(int anio, int mes, int dia, int hora, int minuto) =>
        new(new DateTime(anio, mes, dia, hora, minuto, 0, DateTimeKind.Local));

    [Fact]
    public async Task La_Mesa_sin_recientes_no_muestra_la_lista_y_conserva_su_texto_de_ayuda()
    {
        await _e.Navegacion.IniciarAsync();

        Assert.False(_e.Mesa.HayRecientes);
        Assert.Empty(_e.Mesa.Recientes);
        Assert.Equal(
            "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva.",
            _e.Mesa.SinRecientes);
    }

    [Fact]
    public void La_Mesa_dice_en_que_paso_estas()
    {
        Assert.Equal("Paso 1 de 3 · Abre el PDF", _e.Mesa.LineaDePaso);
    }

    [Fact]
    public async Task La_zona_de_arrastre_mide_420_sin_recientes_y_280_con_ellos_y_las_filas_56()
    {
        await _e.Navegacion.IniciarAsync();
        Assert.Equal(420, _e.Mesa.AltoDeLaZona);

        _e.AlmacenDeRecientes.Guardar(
            [new RecienteDeFirmado(@"C:\Docs\A_firmado.pdf", "A_firmado.pdf", 1, Local(2026, 11, 6, 10, 42))]);
        _e.Mesa.RecargarRecientes();

        Assert.Equal(280, _e.Mesa.AltoDeLaZona);
        Assert.Equal(56, _e.Mesa.AltoDeFila);
    }

    [Fact]
    public async Task La_Mesa_lista_los_recientes_con_su_pagina_o_sin_firma_visible_y_su_fecha()
    {
        _e.AlmacenDeRecientes.Guardar(
        [
            new RecienteDeFirmado(@"C:\Docs\Contrato_firmado.pdf", "Contrato_firmado.pdf", 3, Local(2026, 11, 6, 10, 42)),
            new RecienteDeFirmado(@"C:\Docs\Acta_firmado.pdf", "Acta_firmado.pdf", null, Local(2026, 10, 30, 9, 5)),
        ]);
        await _e.Navegacion.IniciarAsync();

        var mesa = _e.Mesa;

        Assert.True(mesa.HayRecientes);
        Assert.Equal("Firmados hace poco", mesa.TituloRecientes);
        Assert.Collection(
            mesa.Recientes,
            primero =>
            {
                Assert.Equal(@"C:\Docs\Contrato_firmado.pdf", primero.Ruta);
                Assert.Equal("Contrato_firmado.pdf", primero.Nombre);
                Assert.Equal("Página 3", primero.Donde);
                Assert.Equal("6 nov.", primero.Cuando);
                Assert.Equal("Contrato_firmado.pdf, Página 3, 6 nov.. Ver sus firmas", primero.Aria);
                Assert.True(primero.Separador);
            },
            segundo =>
            {
                Assert.Equal("Sin firma visible", segundo.Donde);
                Assert.Equal("30 oct.", segundo.Cuando);
                Assert.False(segundo.Separador);
            });
    }

    [Fact]
    public async Task Firmar_un_documento_lo_anade_a_recientes_y_la_Mesa_lo_muestra_al_volver()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;

        await confirmar.FirmarCommand.ExecuteAsync(null);

        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        var reciente = Assert.Single(_e.AlmacenDeRecientes.Leer());
        Assert.Equal(Path.Combine(_e.Carpeta, "Contrato_firmado.pdf"), reciente.Ruta);
        Assert.Equal("Contrato_firmado.pdf", reciente.Nombre);
        Assert.Null(reciente.Pagina);

        await firmado.FirmarOtroCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        var fila = Assert.Single(_e.Mesa.Recientes);
        Assert.Equal("Contrato_firmado.pdf", fila.Nombre);
        Assert.Equal("Sin firma visible", fila.Donde);
        Assert.Matches(@"^Hoy, \d{2}:\d{2}$", fila.Cuando);
    }

    [Fact]
    public async Task Solo_se_recuerdan_los_10_ultimos_firmados_y_el_mas_reciente_va_primero()
    {
        await _e.Navegacion.IniciarAsync();

        for (var i = 1; i <= 11; i++)
        {
            var resumen = new ResumenDeFirmado(
                Path.Combine(_e.Carpeta, $"Doc{i:00}_firmado.pdf"),
                "María Pérez Díaz",
                Local(2026, 11, 1, 9, 0),
                "Documentos",
                null);
            await _e.Navegacion.NavigateTo<FirmadoViewModel>(resumen);
            await ((FirmadoViewModel)_e.Navegacion.Visible!).FirmarOtroCommand.ExecuteAsync(null);
        }

        var guardados = _e.AlmacenDeRecientes.Leer();
        Assert.Equal(10, guardados.Count);
        Assert.Equal("Doc11_firmado.pdf", guardados[0].Nombre);
        Assert.Equal("Doc02_firmado.pdf", guardados[^1].Nombre);
        Assert.DoesNotContain(guardados, r => r.Nombre == "Doc01_firmado.pdf");
        Assert.Equal(10, _e.Mesa.Recientes.Count);
        Assert.Equal("Doc11_firmado.pdf", _e.Mesa.Recientes[0].Nombre);
    }
}
