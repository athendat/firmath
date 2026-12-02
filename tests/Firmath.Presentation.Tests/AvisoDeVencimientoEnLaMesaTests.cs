// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Importar;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>Historias 22 y 23: la Mesa avisa cuando el certificado activo o uno recordado vence dentro de 30 días.</summary>
public sealed class AvisoDeVencimientoEnLaMesaTests : IDisposable
{
    // Mediodía UTC: la fecha de vencimiento cae el mismo día en cualquier zona horaria razonable.
    private static readonly DateTimeOffset Ahora = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private readonly Escenario _e = new();

    public AvisoDeVencimientoEnLaMesaTests() => _e.Reloj.Ahora = Ahora;

    public void Dispose() => _e.Dispose();

    private async Task ImportarAsync(string nombre, string sujeto, DateTimeOffset hasta)
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        await importar.AbrirArchivoAsync(_e.Certificado(nombre, sujeto, hasta));
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        importar.Recordar = true;
        await importar.ContinuarCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Con_un_certificado_recordado_que_vence_pronto_la_Mesa_avisa_con_la_fecha()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado vence el 12 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public async Task El_aviso_aparece_hasta_30_dias_antes_del_vencimiento_y_no_antes(int diasHastaVencer, bool avisa)
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(diasHastaVencer));

        _e.Mesa.Actualizar();

        Assert.Equal(avisa, _e.Mesa.AvisoDeVencimiento.Length > 0);
    }
}
