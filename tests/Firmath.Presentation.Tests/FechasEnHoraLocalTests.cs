// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3: las fechas de vigencia se muestran en la hora del teléfono o del PC, no en UTC. El certificado vence a las 02:00 UTC,
/// una hora en la que en América el día local es el anterior.
/// </summary>
public sealed class FechasEnHoraLocalTests : IDisposable
{
    private static readonly DateTimeOffset Vence = new(2028, 3, 14, 2, 0, 0, TimeSpan.Zero);

    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    /// <summary>El día de <see cref="Vence"/> en la zona horaria de este equipo, calculado con el desfase de la zona.</summary>
    private static int DiaLocal => (Vence + TimeZoneInfo.Local.GetUtcOffset(Vence)).Day;

    [Fact]
    public async Task Importar_muestra_el_valido_hasta_en_hora_local()
    {
        var vm = _e.Crear<ImportarCertificadoViewModel>();
        await vm.AbrirArchivoAsync(_e.Certificado(hasta: Vence));
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.Equal($"{DiaLocal} de marzo de 2028", vm.ValidoHasta);
    }

    [Fact]
    public async Task Mis_certificados_muestra_el_valido_hasta_en_hora_local()
    {
        await _e.Navegacion.IniciarAsync();
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        await importar.AbrirArchivoAsync(_e.Certificado(hasta: Vence));
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);

        await _e.Navegacion.NavigateTo<CertificadosViewModel>();

        var vm = Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
        Assert.Equal($"Válido hasta el {DiaLocal} de marzo de 2028.", Assert.Single(vm.Certificados).Texto);
    }
}
