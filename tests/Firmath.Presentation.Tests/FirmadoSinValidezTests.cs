// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Reflection;

using Firmath.Presentation.Firmado;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// #31: Firmado no afirma que la firma es válida. La validez la decide Verificar, y depende de la autoridad del
/// certificado con el que se firmó; Firmado no la comprueba, así que ningún texto suyo puede decir «válido».
/// Se firma con el certificado de prueba, cuya autoridad no está entre las de confianza.
/// </summary>
public sealed class FirmadoSinValidezTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task<FirmadoViewModel> FirmarAsync()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var confirmar = await _e.SeguirSinFirmaVisibleAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        return Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task El_sello_de_Firmado_dice_solo_FIRMADO()
    {
        var firmado = await FirmarAsync();

        Assert.Equal("FIRMADO", firmado.SelloPalabra);
    }

    [Fact]
    public async Task Ningun_texto_de_Firmado_dice_que_la_firma_es_valida()
    {
        var firmado = await FirmarAsync();

        var textos = typeof(FirmadoViewModel)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string))
            .Select(p => (Nombre: p.Name, Valor: (string?)p.GetValue(firmado)))
            .ToList();

        Assert.NotEmpty(textos);
        var conValidez = textos
            .Where(t => t.Valor?.Contains("válid", StringComparison.OrdinalIgnoreCase) == true)
            .Select(t => $"{t.Nombre} = «{t.Valor}»")
            .ToList();
        Assert.Empty(conValidez);
    }
}
