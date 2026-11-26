// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>S3: recordar el certificado en Importar, la etiqueta de la cabecera y el aviso de la Mesa.</summary>
public sealed class MiCertificadoEnLaMesaTests : IDisposable
{
    private static readonly string[] Meses =
        ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];

    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private static string FechaSinAnio(DateTimeOffset f) => $"{f.Day} de {Meses[f.Month - 1]}";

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
    public async Task Sin_ningun_certificado_la_Mesa_no_muestra_etiqueta_ni_aviso()
    {
        await _e.Navegacion.IniciarAsync();

        _e.Mesa.Actualizar();

        Assert.False(_e.Mesa.HayEtiquetaDeCertificado);
        Assert.False(_e.Mesa.HayAviso);
    }

    [Fact]
    public async Task La_etiqueta_de_un_certificado_vigente_dice_hasta_cuando_y_no_es_ambar()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));

        _e.Mesa.Actualizar();

        Assert.True(_e.Mesa.HayEtiquetaDeCertificado);
        Assert.Equal("María Pérez Díaz · vigente hasta mar. 2028", _e.Mesa.EtiquetaDeCertificado);
        Assert.Equal("Certificado de María Pérez Díaz, vigente hasta marzo de 2028. Ver mis certificados", _e.Mesa.EtiquetaDeCertificadoAccesible);
        Assert.False(_e.Mesa.EtiquetaDeCertificadoAmbar);
        Assert.False(_e.Mesa.HayAviso);
    }

    [Fact]
    public async Task Con_30_dias_o_menos_la_etiqueta_se_vuelve_ambar_y_la_Mesa_avisa_con_un_solo_certificado()
    {
        await _e.Navegacion.IniciarAsync();
        var vence = DateTimeOffset.UtcNow.AddDays(29);
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", vence);

        _e.Mesa.Actualizar();

        Assert.Equal("María Pérez Díaz · vence pronto", _e.Mesa.EtiquetaDeCertificado);
        Assert.Equal("Certificado de María Pérez Díaz, vence pronto. Ver mis certificados", _e.Mesa.EtiquetaDeCertificadoAccesible);
        Assert.True(_e.Mesa.EtiquetaDeCertificadoAmbar);
        Assert.True(_e.Mesa.HayAviso);
        Assert.Equal($"Tu certificado vence el {FechaSinAnio(vence)}.", _e.Mesa.AvisoFrase);
        Assert.Equal("Renuévalo antes para seguir firmando.", _e.Mesa.AvisoResto);
    }

    [Fact]
    public async Task Con_varios_certificados_el_aviso_dice_de_quien_es_el_que_vence()
    {
        await _e.Navegacion.IniciarAsync();
        var vence = DateTimeOffset.UtcNow.AddDays(10);
        await ImportarAsync("athendat.p12", "CN=ATHENDAT S.R.L., O=ATHENDAT S.R.L., C=CU", vence);
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));

        _e.Mesa.Actualizar();

        Assert.True(_e.Mesa.HayAviso);
        Assert.Equal($"Tu certificado de ATHENDAT S.R.L. vence el {FechaSinAnio(vence)}.", _e.Mesa.AvisoFrase);
    }

    [Fact]
    public async Task Un_certificado_que_aun_no_vence_pronto_no_provoca_aviso_aunque_haya_otro()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("a.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(31));

        _e.Mesa.Actualizar();

        Assert.False(_e.Mesa.HayAviso);
        Assert.False(_e.Mesa.EtiquetaDeCertificadoAmbar);
    }

    [Fact]
    public async Task Pulsar_la_etiqueta_o_el_aviso_abre_Mis_certificados()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(5));

        await _e.Mesa.AbrirMisCertificadosCommand.ExecuteAsync(null);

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
