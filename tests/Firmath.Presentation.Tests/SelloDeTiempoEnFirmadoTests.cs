// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;

using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3: el sello de tiempo al firmar. La TSA es simulada y local (nunca se abre una conexión real): Firmado avisa, en
/// ámbar, solo cuando se pidió el sello y la TSA falló.
/// </summary>
public sealed class SelloDeTiempoEnFirmadoTests : IDisposable
{
    private const string Aviso = "Firmado sin sello de tiempo: la hora es la de tu equipo.";
    private const string Direccion = "https://tsa.ejemplo.test/tsr";
    private readonly TsaSimulada _tsa = new();
    private readonly Escenario _e;

    public SelloDeTiempoEnFirmadoTests() =>
        _e = new Escenario(plataforma: servicios => servicios.AddSingleton<ITimestampClient>(_tsa));

    public void Dispose()
    {
        _tsa.Dispose();
        _e.Dispose();
    }

    private async Task<Confirmar.ConfirmarViewModel> LlegarAConfirmarAsync(bool sello, string direccion)
    {
        _e.AlmacenAjustes.Guardar(_e.AlmacenAjustes.Cargar(_e.Carpeta) with { AnadirSelloDeTiempo = sello, DireccionDelSello = direccion });
        return await LlegarAConfirmarSinGuardarAjustesAsync(_e);
    }

    private static async Task<Confirmar.ConfirmarViewModel> LlegarAConfirmarSinGuardarAjustesAsync(Escenario e)
    {
        await e.Navegacion.IniciarAsync();
        await e.ElegirCertificadoAsync();
        e.Picker.Pdf = e.Entorno.Pdf("Contrato.pdf");
        await e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var confirmar = await e.SeguirSinFirmaVisibleAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        return confirmar;
    }

    private async Task<FirmadoViewModel> FirmarAsync(bool sello, string direccion)
    {
        var confirmar = await LlegarAConfirmarAsync(sello, direccion);
        await confirmar.FirmarCommand.ExecuteAsync(null);
        return Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Si_la_TSA_falla_Firmado_avisa_de_que_no_hay_sello_y_el_documento_queda_firmado()
    {
        _tsa.Falla = true;

        var firmado = await FirmarAsync(sello: true, Direccion);

        Assert.Equal(1, _tsa.Llamadas);
        Assert.True(firmado.HayAvisoDeSello);
        Assert.Equal(Aviso, firmado.AvisoDeSello);
        Assert.Equal("Contrato_firmado.pdf", firmado.NombreDelArchivo);
        Assert.True(File.Exists(Path.Combine(_e.Carpeta, firmado.NombreDelArchivo)));
    }

    [Fact]
    public async Task Si_la_TSA_responde_no_hay_aviso()
    {
        var firmado = await FirmarAsync(sello: true, Direccion);

        Assert.Equal(1, _tsa.Llamadas);
        Assert.False(firmado.HayAvisoDeSello);
    }

    [Fact]
    public async Task Con_el_sello_apagado_no_hay_aviso_ni_se_llama_a_la_TSA()
    {
        _tsa.Falla = true;

        var firmado = await FirmarAsync(sello: false, Direccion);

        Assert.Equal(0, _tsa.Llamadas);
        Assert.False(firmado.HayAvisoDeSello);
    }

    /// <summary>
    /// Regresión de #75: un ajustes.json escrito a mano con dirección del sello pero sin el campo AnadirSelloDeTiempo
    /// carga el sello apagado, así que la firma no llama a la TSA. Con el predeterminado antiguo (encendido) sí la llamaría.
    /// </summary>
    [Fact]
    public async Task Con_el_archivo_de_ajustes_sin_el_campo_del_sello_no_se_contacta_con_la_TSA()
    {
        using var datos = new Entorno();
        var ruta = datos.Ruta("ajustes.json");
        File.WriteAllText(ruta, """{ "DireccionDelSello": "https://tsa.ejemplo.test/tsr" }""");
        using var e = new Escenario(plataforma: servicios => servicios
            .AddSingleton<ITimestampClient>(_tsa)
            .AddSingleton<ISettingsStore>(new ArchivoDeAjustes(ruta)));
        _tsa.Falla = true;
        var confirmar = await LlegarAConfirmarSinGuardarAjustesAsync(e);

        await confirmar.FirmarCommand.ExecuteAsync(null);

        var firmado = Assert.IsType<FirmadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(0, _tsa.Llamadas);
        Assert.False(firmado.HayAvisoDeSello);
    }

    /// <summary>
    /// Regresión de #74: con el archivo de ajustes ilegible al firmar, se usan los predeterminados (dirección vacía y sello
    /// apagado) y no se pide sello. No prueba el predeterminado de #75; eso lo prueba la prueba anterior y AjustesViewModelTests.
    /// </summary>
    [Fact]
    public async Task Con_el_archivo_de_ajustes_ilegible_al_firmar_no_se_anade_sello_de_tiempo()
    {
        _tsa.Falla = true;
        var confirmar = await LlegarAConfirmarSinGuardarAjustesAsync(_e);
        _e.AlmacenAjustes.ErrorAlCargar = new UnauthorizedAccessException("No se puede leer ajustes.");

        await confirmar.FirmarCommand.ExecuteAsync(null);

        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal(0, _tsa.Llamadas);
        Assert.False(firmado.HayAvisoDeSello);
    }

    [Fact]
    public async Task Sin_direccion_no_hay_aviso_ni_se_llama_a_la_TSA()
    {
        _tsa.Falla = true;

        var firmado = await FirmarAsync(sello: true, string.Empty);

        Assert.Equal(0, _tsa.Llamadas);
        Assert.False(firmado.HayAvisoDeSello);
    }

    /// <summary>La TSA se pide fuera del hilo que lanzó el comando: la interfaz sigue libre mientras se espera la red.</summary>
    [Fact]
    public async Task La_TSA_se_pide_fuera_del_hilo_de_la_interfaz()
    {
        var confirmar = await LlegarAConfirmarAsync(sello: true, Direccion);
        _tsa.Pausa = new ManualResetEventSlim();

        var firmando = confirmar.FirmarCommand.ExecuteAsync(null);

        // Si la TSA se hubiera pedido en este hilo, el comando no habría vuelto hasta terminar.
        Assert.True(_tsa.Entro.Wait(TimeSpan.FromSeconds(10)));
        Assert.False(firmando.IsCompleted);
        Assert.True(confirmar.Firmando);
        _tsa.Pausa.Set();
        await firmando;
        Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.False(confirmar.Firmando);
    }

    /// <summary>Una TSA local con BouncyCastle que cuenta las llamadas, puede fallar y puede quedarse esperando.</summary>
    private sealed class TsaSimulada : ITimestampClient, IDisposable
    {
        private readonly TsaDePrueba _local = new();

        public bool Falla { get; set; }

        public int Llamadas { get; private set; }

        /// <summary>Si no es null, la TSA espera a que se libere antes de responder (como una red lenta).</summary>
        public ManualResetEventSlim? Pausa { get; set; }

        public ManualResetEventSlim Entro { get; } = new();

        public byte[] Sellar(Uri direccion, byte[] huella, AlgoritmoHash hash)
        {
            Llamadas++;
            Entro.Set();
            // El tiempo de espera evita colgar la prueba si el comando bloqueara el hilo que debe liberarla.
            Pausa?.Wait(TimeSpan.FromSeconds(10));
            return Falla ? throw new InvalidOperationException("La TSA simulada no responde.") : _local.Sellar(huella, hash switch
            {
                AlgoritmoHash.Sha384 => HashAlgorithmName.SHA384,
                AlgoritmoHash.Sha512 => HashAlgorithmName.SHA512,
                _ => HashAlgorithmName.SHA256,
            });
        }

        public void Dispose()
        {
            Entro.Dispose();
            Pausa?.Dispose();
        }
    }
}
