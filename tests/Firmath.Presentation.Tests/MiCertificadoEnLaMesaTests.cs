// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>S3: recordar el certificado en Importar, la tarjeta del certificado en la Mesa.</summary>
public sealed class MiCertificadoEnLaMesaTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task<string> ImportarAsync(string nombre, string sujeto, DateTimeOffset? hasta = null, bool recordar = true)
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        var ruta = _e.Certificado(nombre, sujeto, hasta);
        await importar.AbrirArchivoAsync(ruta);
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        importar.Recordar = recordar;
        await importar.ContinuarCommand.ExecuteAsync(null);
        return ruta;
    }

    [Fact]
    public void En_Importar_la_casilla_de_recordar_viene_marcada_con_los_textos_del_diseno()
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();

        Assert.True(importar.Recordar);
        Assert.Equal("Recordar este certificado en este equipo", importar.RecordarTexto);
        Assert.Equal("Se guarda cifrado con tu cuenta de Windows. La contraseña nunca se guarda.", importar.RecordarAyuda);
    }

    [Fact]
    public async Task Continuar_con_la_casilla_marcada_recuerda_el_p12_tal_cual()
    {
        await _e.Navegacion.IniciarAsync();

        var ruta = await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU");

        var guardado = Assert.Single(_e.Almacen.Listar());
        Assert.Equal(await File.ReadAllBytesAsync(ruta), guardado.Pkcs12);
        Assert.Equal("María Pérez Díaz", guardado.Datos.Titular);
        Assert.True(guardado.Predeterminado);
    }

    [Fact]
    public async Task Continuar_con_la_casilla_desmarcada_no_recuerda_nada_pero_deja_firmar_en_esta_sesion()
    {
        await _e.Navegacion.IniciarAsync();

        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", recordar: false);

        Assert.Empty(_e.Almacen.Listar());
        Assert.True(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Sin_ningun_certificado_la_tarjeta_de_la_Mesa_invita_a_importar_y_lleva_a_Importar()
    {
        await _e.Navegacion.IniciarAsync();

        _e.Mesa.Actualizar();
        var tarjeta = _e.Mesa.Tarjeta;

        Assert.Equal(EstadoDeLaTarjeta.SinCertificado, tarjeta.Estado);
        Assert.Equal("Importa tu certificado", tarjeta.TitularMovil);
        Assert.Equal(string.Empty, tarjeta.PalabraMovil);
        Assert.Equal("Lo necesitas para firmar", tarjeta.RestoMovil);

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Un_certificado_vigente_muestra_titular_y_vigente_hasta_y_lleva_a_Mis_certificados()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));

        _e.Mesa.Actualizar();
        var tarjeta = _e.Mesa.Tarjeta;

        Assert.Equal(EstadoDeLaTarjeta.Vigente, tarjeta.Estado);
        Assert.Equal("María Pérez Díaz", tarjeta.TitularMovil);
        Assert.Equal(string.Empty, tarjeta.PalabraMovil);
        Assert.Equal("Vigente hasta mar. 2028", tarjeta.RestoMovil);
        Assert.Equal(0, tarjeta.DiasQueQuedan);

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Con_30_dias_o_menos_la_tarjeta_dice_vence_pronto_con_los_dias_que_quedan()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(8).AddHours(12));

        _e.Mesa.Actualizar();
        var tarjeta = _e.Mesa.Tarjeta;

        Assert.Equal(EstadoDeLaTarjeta.VencePronto, tarjeta.Estado);
        Assert.Equal("María Pérez Díaz", tarjeta.TitularMovil);
        Assert.Equal("Vence pronto", tarjeta.PalabraMovil);
        Assert.Equal(" · quedan 9 días", tarjeta.RestoMovil);
        Assert.Equal(9, tarjeta.DiasQueQuedan);

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Cuando_queda_un_solo_dia_la_tarjeta_lo_dice_en_singular()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddHours(5));

        _e.Mesa.Actualizar();

        Assert.Equal(1, _e.Mesa.Tarjeta.DiasQueQuedan);
        Assert.Equal(" · queda 1 día", _e.Mesa.Tarjeta.RestoMovil);
    }

    [Fact]
    public async Task Con_31_dias_la_tarjeta_aun_no_avisa()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("a.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(31));

        _e.Mesa.Actualizar();

        Assert.Equal(EstadoDeLaTarjeta.Vigente, _e.Mesa.Tarjeta.Estado);
        Assert.Equal(string.Empty, _e.Mesa.Tarjeta.PalabraMovil);
    }

    [Fact]
    public async Task Un_predeterminado_vencido_se_muestra_vencido_y_lleva_a_Mis_certificados()
    {
        await _e.Navegacion.IniciarAsync();
        var datos = new Firmath.Core.Certificados.DatosDelCertificado(
            "María Pérez Díaz", "Segurmática", Firmath.Core.Certificados.TipoDeTitular.PersonaNatural,
            new DateTimeOffset(2024, 6, 30, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 6, 30, 12, 0, 0, TimeSpan.Zero), "VENCIDO", "01");
        _e.Almacen.Guardar(new Firmath.Core.Certificados.CertificadoGuardado(datos, [1], Predeterminado: true));

        _e.Mesa.Actualizar();
        var tarjeta = _e.Mesa.Tarjeta;

        Assert.Equal(EstadoDeLaTarjeta.Vencido, tarjeta.Estado);
        Assert.Equal("María Pérez Díaz · vencido", tarjeta.TitularMovil);
        Assert.Equal("Importa o elige otro para firmar.", tarjeta.RestoMovil);

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Al_abrir_la_app_de_nuevo_el_certificado_recordado_ya_esta_elegido_y_se_firma_sin_importarlo()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU");

        using var otraSesion = new Escenario(almacen: _e.Almacen);
        await otraSesion.Navegacion.IniciarAsync();
        otraSesion.Mesa.Actualizar();

        Assert.True(otraSesion.Sesion.HayCertificado);
        Assert.Equal("María Pérez Díaz", otraSesion.Sesion.Datos!.Titular);
    }
}
