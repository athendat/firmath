// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// La carpeta por defecto de los firmados es FIRMATH\Firmados en la carpeta del usuario: ni Documentos\Firmados, que
/// Acceso controlado a carpetas de Defender bloquea, ni %APPDATA%, que MSIX redirige a una copia privada del paquete
/// que las demás apps no ven. Un ajuste guardado con una de las antiguas se migra; una carpeta que el usuario eligió se
/// conserva; y el firmado crea su carpeta si no existe.
/// </summary>
public sealed class CarpetaDeFirmadosTests : IDisposable
{
    private const string Usuario = @"C:\Users\ana";

    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private string RutaDeAjustes => Path.Combine(_entorno.Ruta("datos"), "ajustes.json");

    private static string[] Antiguas => [@"C:\Users\ana\Documents\Firmados", @"C:\Users\ana\AppData\Roaming\FIRMATH\Firmados"];

    [Fact]
    public void La_carpeta_por_defecto_es_FIRMATH_Firmados_en_la_carpeta_del_usuario()
    {
        Assert.Equal(Path.Combine(Usuario, "FIRMATH", "Firmados"), CarpetasDeFirmados.Predeterminada(Usuario));
    }

    [Fact]
    public void Sin_ajustes_guardados_la_carpeta_es_la_nueva_por_defecto()
    {
        var nueva = CarpetasDeFirmados.Predeterminada(Usuario);

        var ajustes = new ArchivoDeAjustes(RutaDeAjustes, Antiguas).Cargar(nueva);

        Assert.Equal(nueva, ajustes.CarpetaDeFirmados);
    }

    [Theory]
    [InlineData(@"C:\Users\ana\Documents\Firmados")]
    [InlineData(@"c:\users\ana\documents\firmados")]
    [InlineData(@"C:/Users/ana/Documents/Firmados/")]
    [InlineData(@"C:\Users\ana\DOCUMENTS\FIRMADOS\")]
    [InlineData(@"C:\Users\ana\AppData\Roaming\FIRMATH\Firmados")]
    public void Un_ajuste_con_la_carpeta_antigua_por_defecto_migra_a_la_nueva(string guardada)
    {
        var nueva = CarpetasDeFirmados.Predeterminada(Usuario);
        Directory.CreateDirectory(Path.GetDirectoryName(RutaDeAjustes)!);
        File.WriteAllText(RutaDeAjustes, $$"""{ "CarpetaDeFirmados": "{{guardada.Replace("\\", "\\\\")}}", "SufijoDelFirmado": "_v2" }""");

        var ajustes = new ArchivoDeAjustes(RutaDeAjustes, Antiguas).Cargar(nueva);

        Assert.Equal(nueva, ajustes.CarpetaDeFirmados);
        Assert.Equal("_v2", ajustes.SufijoDelFirmado);
    }

    [Theory]
    [InlineData(@"D:\Trabajo\Firmados")]
    [InlineData(@"C:\Users\ana\Documents\Firmados\Clientes")]
    [InlineData(@"C:\Users\ana\Documents")]
    [InlineData(@"C:\Users\ana\Documents\Firmados2")]
    public void Una_carpeta_elegida_por_el_usuario_se_conserva(string elegida)
    {
        var nueva = CarpetasDeFirmados.Predeterminada(Usuario);
        Directory.CreateDirectory(Path.GetDirectoryName(RutaDeAjustes)!);
        File.WriteAllText(RutaDeAjustes, $$"""{ "CarpetaDeFirmados": "{{elegida.Replace("\\", "\\\\")}}" }""");

        var ajustes = new ArchivoDeAjustes(RutaDeAjustes, Antiguas).Cargar(nueva);

        Assert.Equal(elegida, ajustes.CarpetaDeFirmados);
    }

    [Fact]
    public async Task Firmar_crea_la_carpeta_por_defecto_si_no_existe()
    {
        using var e = new Escenario(carpetaDeFirmados: en => Path.Combine(en.Carpeta, "FIRMATH", "Firmados"));
        await e.Navegacion.IniciarAsync();
        await e.ElegirCertificadoAsync();
        e.Picker.Pdf = e.Entorno.Pdf("Contrato.pdf");
        await e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var confirmar = await e.SeguirSinFirmaVisibleAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        Assert.False(Directory.Exists(e.Carpeta));

        await confirmar.FirmarCommand.ExecuteAsync(null);

        Assert.True(File.Exists(Path.Combine(e.Carpeta, "Contrato_firmado.pdf")));
    }
}
