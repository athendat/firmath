// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 (ticket 06): la tarjeta del certificado predeterminado al pie de la barra lateral. Sus cuatro estados (vigente, vence
/// pronto, vencido, sin certificado), pulsarla y que se actualice al cambiar el predeterminado. Parte de las pruebas de la etiqueta de la Mesa.
/// </summary>
public sealed class TarjetaDelCertificadoTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task ImportarAsync(string nombre, string sujeto, DateTimeOffset? hasta = null)
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        var ruta = _e.Certificado(nombre, sujeto, hasta);
        await importar.AbrirArchivoAsync(ruta);
        importar.Contrasena = Firmath.Pruebas.Comun.CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        importar.Recordar = true;
        await importar.ContinuarCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Con_un_certificado_vigente_la_tarjeta_muestra_titular_y_vigente_hasta_y_no_avisa()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));

        Assert.True(tarjeta.HayCertificado);
        Assert.Equal("María Pérez Díaz", tarjeta.Titular);
        Assert.Equal("Vigente hasta mar. 2028", tarjeta.Linea);
        Assert.False(tarjeta.VencePronto);
        Assert.Equal("Vigente", tarjeta.Palabra);
    }

    [Fact]
    public async Task Con_30_dias_o_menos_la_tarjeta_avisa_con_la_palabra_y_el_icono_de_aviso()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(29));

        Assert.True(tarjeta.HayCertificado);
        Assert.Equal("María Pérez Díaz", tarjeta.Titular);
        Assert.True(tarjeta.VencePronto);
        Assert.Equal("Vence pronto", tarjeta.Palabra);
        Assert.StartsWith("Vence pronto · hasta ", tarjeta.Linea);
    }

    [Fact]
    public async Task Sin_certificado_predeterminado_la_tarjeta_invita_a_importar_y_pulsarla_lleva_a_Importar()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();

        Assert.False(tarjeta.HayCertificado);
        Assert.Equal("Sin certificado predeterminado", tarjeta.Titular);
        Assert.Equal("Importa un certificado para firmar.", tarjeta.Linea);

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Pulsar_la_tarjeta_con_certificado_lleva_a_Mis_certificados_con_la_barra_marcada()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(200));

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
        Assert.Equal(DestinoPrincipal.MisCertificados, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task La_tarjeta_se_actualiza_cuando_cambia_el_predeterminado()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));
        await ImportarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", new DateTimeOffset(2029, 1, 10, 12, 0, 0, TimeSpan.Zero));
        Assert.Equal("María Pérez Díaz", tarjeta.Titular);

        var ana = _e.Almacen.Listar().Single(g => g.Datos.Titular == "Ana Gómez Ruiz");
        _e.Crear<GestionarCertificados>().MarcarPredeterminado(ana.Datos.Huella);

        Assert.Equal("Ana Gómez Ruiz", tarjeta.Titular);
        Assert.Equal("Vigente hasta ene. 2029", tarjeta.Linea);
    }
    private void GuardarVencidoPredeterminado()
    {
        var datos = new DatosDelCertificado(
            "María Pérez Díaz", "Segurmática", TipoDeTitular.PersonaNatural,
            new DateTimeOffset(2024, 6, 30, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 6, 30, 12, 0, 0, TimeSpan.Zero), "VENCIDO", "01");
        _e.Almacen.Guardar(new CertificadoGuardado(datos, [1], Predeterminado: true));
    }

    [Fact]
    public async Task Con_el_predeterminado_vencido_la_tarjeta_lo_muestra_vencido_e_invita_a_elegir_otro()
    {
        await _e.Navegacion.IniciarAsync();
        GuardarVencidoPredeterminado();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        tarjeta.Actualizar(); // guardado sin pasar por GestionarCertificados: la tarjeta (ya creada por la Mesa) no se enteró

        Assert.False(tarjeta.HayCertificado);
        Assert.True(tarjeta.Vencido);
        Assert.Equal("María Pérez Díaz · vencido", tarjeta.Titular);
        Assert.Equal("Importa o elige otro para firmar.", tarjeta.Linea);
        Assert.Equal("Vencido", tarjeta.Palabra);
        Assert.Equal("Certificado de María Pérez Díaz, vencido. Ver mis certificados", tarjeta.Accesible);
        Assert.False(tarjeta.VencePronto);
    }

    [Fact]
    public async Task Pulsar_la_tarjeta_con_el_predeterminado_vencido_lleva_a_Mis_certificados_para_anadir_o_elegir_otro()
    {
        await _e.Navegacion.IniciarAsync();
        GuardarVencidoPredeterminado();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        tarjeta.Actualizar(); // guardado sin pasar por GestionarCertificados: la tarjeta (ya creada por la Mesa) no se enteró

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
        Assert.Equal(DestinoPrincipal.MisCertificados, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task La_tarjeta_muestra_un_solo_icono_segun_su_estado()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        Assert.Equal((false, false, false, true), Iconos(tarjeta));

        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(200));
        Assert.Equal((true, false, false, false), Iconos(tarjeta));

        _e.Reloj.Ahora = DateTimeOffset.UtcNow.AddDays(180);
        tarjeta.Actualizar();
        Assert.Equal((false, true, false, false), Iconos(tarjeta));

        _e.Reloj.Ahora = DateTimeOffset.UtcNow.AddDays(400);
        tarjeta.Actualizar();
        Assert.Equal((false, false, true, false), Iconos(tarjeta));
    }

    private static (bool Vigente, bool Aviso, bool Vencido, bool Importar) Iconos(TarjetaDelCertificado t) =>
        (t.MostrarVigente, t.MostrarAviso, t.MostrarVencido, t.MostrarImportar);
}
