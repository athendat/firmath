// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Certificados;
using Firmath.Infrastructure.Certificados;
using Firmath.Pruebas.Comun;

namespace Firmath.Core.Tests;

public sealed class ImportarCertificadoTests
{
    private readonly RelojFijo reloj = new();

    private ImportarCertificado CasoDeUso() => new(new LectorPkcs12(), reloj);

    [Fact]
    public void Un_certificado_valido_se_abre_y_muestra_titular_emisor_tipo_y_validez()
    {
        var desde = DateTimeOffset.UtcNow.AddDays(-10);
        var hasta = DateTimeOffset.UtcNow.AddDays(200);
        var p12 = CertificadosDePrueba.Pkcs12(
            sujeto: "CN=Ana Pérez Díaz, C=CU", desde: desde, hasta: hasta,
            emisor: "CN=Autoridad de Certificación de Prueba, O=Organización de Prueba, C=CU");

        var r = CasoDeUso().Ejecutar(p12, CertificadosDePrueba.Contrasena);

        Assert.Null(r.Error);
        using var c = Assert.IsType<CertificadoAbierto>(r.Certificado);
        Assert.True(c.Certificado.HasPrivateKey);
        var datos = Assert.IsType<DatosDelCertificado>(r.Datos);
        Assert.Equal("Ana Pérez Díaz", datos.Titular);
        Assert.Equal("Autoridad de Certificación de Prueba", datos.Emisor);
        Assert.Equal(TipoDeTitular.PersonaNatural, datos.Tipo);
        Assert.Equal(desde.ToUnixTimeSeconds(), datos.ValidoDesde.ToUnixTimeSeconds());
        Assert.Equal(hasta.ToUnixTimeSeconds(), datos.ValidoHasta.ToUnixTimeSeconds());
    }

    [Theory]
    [InlineData("CN=Autoridad de Prueba, OU=Centro, O=Organización de Prueba/XETID, L=Boyeros, C=CU", "Autoridad de Prueba")]
    [InlineData("OU=Centro, O=Organización de Prueba/XETID, C=CU", "Organización de Prueba/XETID")]
    [InlineData("OU=Solo unidad, C=CU", "Solo unidad")]
    public void El_emisor_es_el_CN_del_emisor_y_si_falta_su_O_y_si_falta_su_nombre_simple(string emisor, string esperado)
    {
        var p12 = CertificadosDePrueba.Pkcs12(sujeto: "CN=Ana Pérez Díaz, C=CU", emisor: emisor);

        var r = CasoDeUso().Ejecutar(p12, CertificadosDePrueba.Contrasena);

        using var c = r.Certificado;
        Assert.Equal(esperado, r.Datos!.Emisor);
    }

    [Fact]
    public void Una_contrasena_incorrecta_se_rechaza()
    {
        var r = CasoDeUso().Ejecutar(CertificadosDePrueba.Pkcs12(), "otra-clave");

        Assert.Equal(ErrorDeCertificado.ContrasenaIncorrecta, r.Error);
        Assert.Null(r.Certificado);
    }

    [Fact]
    public void Un_certificado_sin_uso_de_firma_se_rechaza()
    {
        var p12 = CertificadosDePrueba.Pkcs12(uso: X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment);

        var r = CasoDeUso().Ejecutar(p12, CertificadosDePrueba.Contrasena);

        Assert.Equal(ErrorDeCertificado.SinUsoDeFirma, r.Error);
        Assert.Null(r.Certificado);
    }

    [Fact]
    public void Un_certificado_vencido_se_rechaza()
    {
        var p12 = CertificadosDePrueba.Pkcs12(desde: DateTimeOffset.UtcNow.AddYears(-2), hasta: DateTimeOffset.UtcNow.AddDays(-1));

        var r = CasoDeUso().Ejecutar(p12, CertificadosDePrueba.Contrasena);

        Assert.Equal(ErrorDeCertificado.Vencido, r.Error);
        Assert.Null(r.Certificado);
    }

    [Fact]
    public void Un_certificado_vigente_hoy_se_rechaza_si_el_reloj_ya_paso_su_vencimiento()
    {
        reloj.Ahora = DateTimeOffset.UtcNow.AddYears(2);

        var r = CasoDeUso().Ejecutar(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena);

        Assert.Equal(ErrorDeCertificado.Vencido, r.Error);
    }

    [Theory]
    [InlineData("CN=Ana Pérez, G=Ana, SN=Pérez, O=Empresa XETID, C=CU", TipoDeTitular.PersonaNatural)]
    [InlineData("CN=Ana Pérez Díaz, C=CU", TipoDeTitular.PersonaNatural)]
    [InlineData("CN=Empresa de Servicios ATHENDAT, O=ATHENDAT, C=CU", TipoDeTitular.PersonaJuridica)]
    [InlineData("CN=ATHENDAT, O=ATHENDAT, C=CU", TipoDeTitular.PersonaJuridica)]
    [InlineData("CN=Ministerio de Prueba, C=CU", TipoDeTitular.PersonaJuridica)]
    [InlineData("CN=Contabilidad, O=ATHENDAT, C=CU", TipoDeTitular.SinDeterminar)]
    public void Deduce_persona_natural_o_juridica_con_la_heuristica_de_la_demo(string sujeto, TipoDeTitular esperado)
    {
        var r = CasoDeUso().Ejecutar(CertificadosDePrueba.Pkcs12(sujeto: sujeto), CertificadosDePrueba.Contrasena);

        using var c = r.Certificado;
        Assert.Equal(esperado, r.Datos!.Tipo);
    }
}
