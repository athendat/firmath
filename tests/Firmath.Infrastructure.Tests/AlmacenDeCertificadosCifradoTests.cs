// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Text;

using Firmath.Core.Certificados;
using Firmath.Infrastructure.Certificados;
using Firmath.Pruebas.Comun;

namespace Firmath.Infrastructure.Tests;

/// <summary>
/// S1: el almacén cifrado de Android, con un cifrador AES-GCM de .NET en lugar del de Android Keystore
/// (ese es S4, manual). Comprueba el archivo, el formato del blob y la ida y vuelta.
/// </summary>
public sealed class AlmacenDeCertificadosCifradoTests : IDisposable
{
    private readonly Entorno _entorno = new();
    private readonly byte[] _clave = RandomNumberGenerator.GetBytes(32);

    public void Dispose() => _entorno.Dispose();

    private AlmacenDeCertificadosCifrado Almacen(byte[]? clave = null) =>
        new(_entorno.Carpeta, new CifradorAesGcmDePrueba(clave ?? _clave));

    private static CertificadoGuardado UnCertificado(string titular = "María Pérez Díaz", bool predeterminado = true)
    {
        var p12 = CertificadosDePrueba.Pkcs12(sujeto: $"CN={titular}, O=Softel, C=CU");
        using var c = CertificadosDePrueba.Cargar(p12);
        return new CertificadoGuardado(ReglasDeCertificado.Datos(c), p12, predeterminado);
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

        var archivos = Directory.EnumerateFiles(_entorno.Carpeta, "*", SearchOption.AllDirectories).ToList();
        Assert.NotEmpty(archivos);
        foreach (var archivo in archivos)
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
    public void Con_otra_clave_el_archivo_no_se_abre_y_se_trata_como_vacio()
    {
        // Es lo que pasa si Android pierde la clave de Keystore (restauración, cambio de bloqueo): sin cuelgues.
        Almacen().Guardar(UnCertificado());

        Assert.Empty(Almacen(RandomNumberGenerator.GetBytes(32)).Listar());
    }

    [Fact]
    public void Un_archivo_danado_se_trata_como_vacio_y_se_puede_volver_a_guardar()
    {
        Almacen().Guardar(UnCertificado());
        File.WriteAllBytes(Path.Combine(_entorno.Carpeta, AlmacenDeCertificadosCifrado.NombreDelArchivo), [1, 2, 3, 4]);

        Assert.Empty(Almacen().Listar());

        Almacen().Guardar(UnCertificado("Ana Gómez Ruiz"));
        Assert.Single(Almacen().Listar());
    }

    [Fact]
    public void Un_blob_con_un_byte_cambiado_no_se_abre()
    {
        Almacen().Guardar(UnCertificado());
        var ruta = Path.Combine(_entorno.Carpeta, AlmacenDeCertificadosCifrado.NombreDelArchivo);
        var bytes = File.ReadAllBytes(ruta);
        bytes[^1] ^= 0xFF;
        File.WriteAllBytes(ruta, bytes);

        Assert.Empty(Almacen().Listar());
    }

    [Fact]
    public void El_blob_lleva_version_longitud_del_IV_el_IV_y_el_cifrado_con_su_etiqueta()
    {
        var iv = new byte[12];
        var cifrado = new byte[] { 9, 8, 7, 6, 5, 4, 3, 2, 1, 0, 9, 8, 7, 6, 5, 4, 3 };

        var blob = BlobAesGcm.Empaquetar(iv, cifrado);

        Assert.Equal([1, 12, .. iv, .. cifrado], blob);
        var (ivLeido, cifradoLeido) = BlobAesGcm.Desempaquetar(blob);
        Assert.Equal(iv, ivLeido);
        Assert.Equal(cifrado, cifradoLeido);
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 2, 12, 0, 0 })]
    [InlineData(new byte[] { 1, 12, 0, 0 })]
    public void Un_blob_que_no_es_valido_se_rechaza(byte[] blob)
    {
        Assert.Throws<CryptographicException>(() => BlobAesGcm.Desempaquetar(blob));
    }
}

/// <summary>AES-GCM de .NET con una clave en memoria: hace de Android Keystore en las pruebas.</summary>
internal sealed class CifradorAesGcmDePrueba(byte[] clave) : ICifradorDeBytes
{
    public byte[] Cifrar(byte[] claro, byte[] datosAsociados)
    {
        var iv = RandomNumberGenerator.GetBytes(12);
        var cifrado = new byte[claro.Length + 16];
        using var aes = new AesGcm(clave, 16);
        aes.Encrypt(iv, claro, cifrado.AsSpan(0, claro.Length), cifrado.AsSpan(claro.Length), datosAsociados);
        return BlobAesGcm.Empaquetar(iv, cifrado);
    }

    public byte[] Descifrar(byte[] blob, byte[] datosAsociados)
    {
        var (iv, cifrado) = BlobAesGcm.Desempaquetar(blob);
        var claro = new byte[cifrado.Length - 16];
        using var aes = new AesGcm(clave, 16);
        aes.Decrypt(iv, cifrado.AsSpan(0, claro.Length), cifrado.AsSpan(claro.Length), claro, datosAsociados);
        return claro;
    }
}
