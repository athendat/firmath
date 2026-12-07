// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Infrastructure.Certificados;
using Firmath.Pruebas.Comun;

namespace Firmath.Core.Tests;

public sealed class GestionarCertificadosTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    private readonly RelojFijo _reloj = new(Hoy);
    private readonly AlmacenDeCertificadosEnMemoria _almacen = new();

    private GestionarCertificados Caso() => new(_almacen, _reloj);

    private static DatosDelCertificado Datos(string huella, DateTimeOffset hasta, string titular = "María Pérez Díaz") =>
        new(titular, "Softel", TipoDeTitular.PersonaNatural, Hoy.AddYears(-1), hasta, huella, "01");

    [Theory]
    [InlineData(31, EstadoDeCertificado.Vigente)]
    [InlineData(30, EstadoDeCertificado.VencePronto)]
    [InlineData(1, EstadoDeCertificado.VencePronto)]
    [InlineData(-1, EstadoDeCertificado.Vencido)]
    public void El_estado_cambia_a_Vence_pronto_con_30_dias_o_menos_y_a_Vencido_al_pasar_la_fecha(int dias, EstadoDeCertificado esperado)
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(dias)));

        Assert.Equal(esperado, Assert.Single(caso.Listar()).Estado);
    }

    [Fact]
    public void El_estado_sigue_al_reloj()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(60)));

        _reloj.Ahora = Hoy.AddDays(31);

        Assert.Equal(EstadoDeCertificado.VencePronto, Assert.Single(caso.Listar()).Estado);
    }

    [Fact]
    public void El_primer_certificado_recordado_es_el_predeterminado_y_los_siguientes_no()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));
        caso.Recordar([2], Datos("B", Hoy.AddDays(90)));

        var lista = caso.Listar();
        Assert.True(lista.Single(c => c.Datos.Huella == "A").Predeterminado);
        Assert.False(lista.Single(c => c.Datos.Huella == "B").Predeterminado);
    }

    [Fact]
    public void El_predeterminado_utilizable_es_el_predeterminado_si_no_ha_vencido()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));

        Assert.Equal("A", caso.UsableDefault()!.Datos.Huella);
    }

    [Fact]
    public void Sin_predeterminado_utilizable_si_el_predeterminado_ha_vencido_o_no_hay_ninguno()
    {
        var caso = Caso();
        Assert.Null(caso.UsableDefault());

        caso.Recordar([1], Datos("A", Hoy.AddDays(31)));
        _reloj.Ahora = Hoy.AddDays(40);

        Assert.Null(caso.UsableDefault());
    }

    [Fact]
    public void Recordar_dos_veces_el_mismo_certificado_no_lo_duplica()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));
        caso.Recordar([2], Datos("A", Hoy.AddDays(90)));

        Assert.Single(caso.Listar());
    }

    [Fact]
    public void Marcar_otro_como_predeterminado_deja_uno_solo()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));
        caso.Recordar([2], Datos("B", Hoy.AddDays(90)));

        caso.MarcarPredeterminado("B");

        var lista = caso.Listar();
        Assert.False(lista.Single(c => c.Datos.Huella == "A").Predeterminado);
        Assert.True(lista.Single(c => c.Datos.Huella == "B").Predeterminado);
        Assert.Equal("B", caso.Predeterminado()!.Datos.Huella);
    }

    [Fact]
    public void Un_certificado_vencido_no_se_puede_marcar_como_predeterminado()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));
        caso.Recordar([2], Datos("B", Hoy.AddDays(-5)));

        caso.MarcarPredeterminado("B");

        Assert.Equal("A", caso.Predeterminado()!.Datos.Huella);
    }

    [Fact]
    public void Quitar_el_predeterminado_pasa_la_marca_al_primero_que_siga_sirviendo()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));
        caso.Recordar([2], Datos("B", Hoy.AddDays(-5)));
        caso.Recordar([3], Datos("C", Hoy.AddDays(90)));

        caso.Quitar("A");

        Assert.Equal(["B", "C"], caso.Listar().Select(c => c.Datos.Huella).Order().ToArray());
        Assert.Equal("C", caso.Predeterminado()!.Datos.Huella);
    }

    [Fact]
    public void Quitar_el_ultimo_certificado_deja_la_lista_vacia_y_sin_predeterminado()
    {
        var caso = Caso();
        caso.Recordar([1], Datos("A", Hoy.AddDays(90)));

        caso.Quitar("A");

        Assert.Empty(caso.Listar());
        Assert.Null(caso.Predeterminado());
    }

    [Fact]
    public void El_almacen_guarda_el_p12_tal_cual()
    {
        var caso = Caso();
        byte[] p12 = [9, 8, 7];
        caso.Recordar(p12, Datos("A", Hoy.AddDays(90)));

        Assert.Equal(p12, Assert.Single(_almacen.Listar()).Pkcs12);
    }
}
