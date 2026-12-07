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
        // El reloj fijo va en el pasado: «desde» debe ser relativo a él, no al día real, o el certificado aún no valdría.
        await importar.AbrirArchivoAsync(_e.Certificado(nombre, sujeto, hasta, desde: Ahora.AddYears(-1)));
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

        Assert.Equal(avisa, _e.Mesa.HayAvisoDeVencimiento);
    }

    [Fact]
    public async Task Con_29_dias_y_23_horas_que_faltan_la_Mesa_avisa()
    {
        // La hora del día no coincide con la de ahora: el umbral se mide en instantes, no en días completos.
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(29).AddHours(23));

        _e.Mesa.Actualizar();

        Assert.True(_e.Mesa.HayAvisoDeVencimiento);
    }

    [Fact]
    public async Task Un_segundo_mas_alla_de_30_dias_la_Mesa_no_avisa()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(30).AddSeconds(1));

        _e.Mesa.Actualizar();

        Assert.False(_e.Mesa.HayAvisoDeVencimiento);
    }

    [Fact]
    public async Task El_dia_que_se_avisa_es_el_de_la_hora_local_y_no_el_de_UTC()
    {
        // Vence a las 02:00 UTC: en América ese instante cae en el día anterior. Como en FechasEnHoraLocalTests, el
        // día esperado sale del desfase de la zona de este equipo.
        var vence = new DateTimeOffset(2026, 12, 20, 2, 0, 0, TimeSpan.Zero);
        var diaLocal = (vence + TimeZoneInfo.Local.GetUtcOffset(vence)).Day;
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", vence);

        _e.Mesa.Actualizar();

        Assert.Contains($"vence el {diaLocal} de diciembre de 2026.", _e.Mesa.AvisoDeVencimiento);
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
        // Juan también vence dentro de los 30 días, pero importarlo no cambia el predeterminado: María sigue activa.
        await ImportarAsync("juan.p12", "CN=Juan Pérez Ruiz, O=Softel, C=CU", Ahora.AddDays(20));

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado de María Pérez Díaz vence el 12 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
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

    [Fact]
    public async Task Con_un_recordado_y_un_activo_distinto_que_vencen_pronto_el_aviso_nombra_al_activo()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));
        // Juan es el activo (última importación) y no está recordado: hay dos certificados en juego.
        await ImportarAsync("juan.p12", "CN=Juan Pérez Ruiz, O=Softel, C=CU", Ahora.AddDays(20), recordar: false);

        _e.Mesa.Actualizar();

        Assert.Equal("Tu certificado de Juan Pérez Ruiz vence el 22 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
    }

    [Fact]
    public async Task Con_un_activo_vencido_y_un_recordado_que_vence_pronto_el_aviso_nombra_al_que_vence()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Ahora.AddDays(10));
        await ImportarAsync("juan.p12", "CN=Juan Pérez Ruiz, O=Softel, C=CU", Ahora.AddDays(5), recordar: false);
        _e.Reloj.Ahora = Ahora.AddDays(6);

        _e.Mesa.Actualizar();

        // Juan ya venció: la Mesa no puede decir «Tu certificado vence el…» junto a su tarjeta de vencido.
        Assert.Equal("Tu certificado de María Pérez Díaz vence el 12 de diciembre de 2026. Renuévalo antes para seguir firmando.", _e.Mesa.AvisoDeVencimiento);
    }
}
