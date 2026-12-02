// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;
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

    private async Task ImportarAsync(string nombre, string sujeto, DateTimeOffset hasta, bool recordar = true)
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        await importar.AbrirArchivoAsync(_e.Certificado(nombre, sujeto, hasta));
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        importar.Recordar = recordar;
        await importar.ContinuarCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Con_un_certificado_recordado_que_vence_pronto_la_Mesa_avisa_con_la_fecha()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado vence el 12 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
        Assert.True(_e.Mesa.HayAvisoDeVencimiento);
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

    [Fact]
    public async Task Un_certificado_ya_vencido_no_avisa_que_vence_pronto_y_la_tarjeta_muestra_vencido()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(5));
        _e.Reloj.Ahora = Ahora.AddDays(6);

        _e.Mesa.Actualizar();

        Assert.Equal(string.Empty, _e.Mesa.AvisoDeVencimiento);
        Assert.False(_e.Mesa.HayAvisoDeVencimiento);
        Assert.Equal(EstadoDeLaTarjeta.Vencido, _e.Mesa.Tarjeta.Estado);
    }

    [Fact]
    public async Task Un_certificado_activo_no_recordado_que_vence_pronto_tambien_avisa()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10), recordar: false);

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado vence el 12 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
    }

    [Fact]
    public async Task Al_quitar_en_Mis_certificados_el_certificado_que_avisaba_la_Mesa_deja_de_avisar()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));
        await ImportarAsync("juan.p12", "CN=Juan Pérez Ruiz, O=Softel, C=CU", Ahora.AddDays(200));
        _e.Mesa.Actualizar();
        Assert.Contains("María Pérez Díaz", _e.Mesa.AvisoDeVencimiento);

        var vm = _e.Crear<CertificadosViewModel>();
        vm.Actualizar();
        var fila = vm.Certificados.Single(c => c.Titular == "María Pérez Díaz");
        fila.QuitarCommand.Execute(null);
        fila.ConfirmarQuitarCommand.Execute(null);

        // Al volver a la Mesa se vuelve a calcular el aviso.
        _e.Mesa.Actualizar();

        Assert.Equal(string.Empty, _e.Mesa.AvisoDeVencimiento);
    }

    [Fact]
    public async Task Con_varios_certificados_el_aviso_nombra_el_titular_del_activo_si_vence_pronto()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));
        // Juan queda como activo (la última importación) y también vence dentro de los 30 días.
        await ImportarAsync("juan.p12", "CN=Juan Pérez Ruiz, O=Softel, C=CU", Ahora.AddDays(20));

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado de Juan Pérez Ruiz vence el 22 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
    }

    [Fact]
    public async Task Con_varios_certificados_y_un_activo_vigente_el_aviso_nombra_el_que_antes_vence()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));
        await ImportarAsync("juan.p12", "CN=Juan Pérez Ruiz, O=Softel, C=CU", Ahora.AddDays(200));

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado de María Pérez Díaz vence el 12 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
    }
}
