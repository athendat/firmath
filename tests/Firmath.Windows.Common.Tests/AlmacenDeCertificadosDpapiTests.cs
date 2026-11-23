// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text;

using Firmath.Core.Certificados;
using Firmath.Pruebas.Comun;
using Firmath.Windows.Common.Certificados;

namespace Firmath.Windows.Common.Tests;

/// <summary>DPAPI de CurrentUser real, sobre una carpeta temporal y con certificados autofirmados generados aquí.</summary>
public sealed class AlmacenDeCertificadosDpapiTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private AlmacenDeCertificadosDpapi Almacen() => new(_entorno.Carpeta);

    private static CertificadoGuardado UnCertificado(string titular = "María Pérez Díaz", bool predeterminado = true)
    {
        var p12 = CertificadosDePrueba.Pkcs12(sujeto: $"CN={titular}, O=Softel, C=CU");
        using var c = CertificadosDePrueba.Cargar(p12);
        return new CertificadoGuardado(Core.Certificados.ReglasDeCertificado.Datos(c), p12, predeterminado);
    }

    [Fact]
    public void Lo_guardado_se_recupera_igual_desde_otra_instancia()
    {
        var guardado = UnCertificado();
        Almacen().Guardar(guardado);

        var leido = Assert.Single(Almacen().Listar());

        Assert.Equal(guardado.Pkcs12, leido.Pkcs12);
        Assert.Equal(guardado.Datos, leido.Datos);
        Assert.True(leido.Predeterminado);
    }

    [Fact]
    public void En_disco_ni_el_p12_ni_el_titular_se_ven_en_claro()
    {
        var guardado = UnCertificado();
        Almacen().Guardar(guardado);

        foreach (var archivo in Directory.EnumerateFiles(_entorno.Carpeta, "*", SearchOption.AllDirectories))
        {
            var bytes = File.ReadAllBytes(archivo);
            Assert.False(bytes.AsSpan().IndexOf(guardado.Pkcs12.AsSpan(0, 64)) >= 0, "el .p12 está en claro");
            Assert.False(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes("María")) >= 0, "el titular está en claro");
        }
    }

    [Fact]
    public void Guardar_con_la_misma_huella_reemplaza_y_Quitar_borra()
    {
        var almacen = Almacen();
        var a = UnCertificado("Ana Gómez Ruiz");
        var b = UnCertificado("Beto Ríos Soto", predeterminado: false);
        almacen.Guardar(a);
        almacen.Guardar(b);
        almacen.Guardar(a with { Predeterminado = false });

        Assert.Equal(2, Almacen().Listar().Count);
        Assert.False(Almacen().Listar().Single(c => c.Datos.Huella == a.Datos.Huella).Predeterminado);

        almacen.Quitar(a.Datos.Huella);

        Assert.Equal(b.Datos.Huella, Assert.Single(Almacen().Listar()).Datos.Huella);
    }

    [Fact]
    public void Sin_nada_guardado_la_lista_esta_vacia()
    {
        Assert.Empty(Almacen().Listar());
    }

    [Fact]
    public void Un_archivo_que_DPAPI_no_puede_abrir_se_trata_como_vacio_sin_romper_la_app()
    {
        Almacen().Guardar(UnCertificado());
        File.WriteAllBytes(Path.Combine(_entorno.Carpeta, AlmacenDeCertificadosDpapi.NombreDelArchivo), [1, 2, 3, 4]);

        Assert.Empty(Almacen().Listar());
    }
}
