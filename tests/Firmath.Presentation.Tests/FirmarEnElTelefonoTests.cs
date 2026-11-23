// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.RegularExpressions;

using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 del flujo de firmar en Android: los mismos ViewModels, con el firmado llevado a
/// Archivos › FIRMATH › Firmados por el guardado de la plataforma (MediaStore, simulado aquí).
/// </summary>
public sealed partial class FirmarEnElTelefonoTests : IDisposable
{
    private readonly GuardadoEnTelefonoSimulado _guardado = new();
    private readonly CompartirSimulado _compartir = new();
    private readonly Escenario _e;

    public FirmarEnElTelefonoTests()
    {
        _e = new Escenario(plataforma: s => s
            .AddSingleton<IGuardadoDeFirmados>(_guardado)
            .AddSingleton<IShareService>(_compartir)
            // Android todavía no muestra páginas: sin Colocar, de la Mesa a Confirmar.
            .AddSingleton<IPdfPageRenderer>(new SinPaginas()));
    }

    public void Dispose() => _e.Dispose();

    [GeneratedRegex(@"^FIRMATH › Firmados · María Pérez Díaz · \d{2}/\d{2}/\d{4}, \d{2}:\d{2}$")]
    private static partial Regex DetalleEnElTelefono();

    private async Task<ConfirmarViewModel> LlegarAConfirmarAsync()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Confirmar_nombra_el_documento_en_la_cabecera_y_dice_que_el_firmado_va_a_Archivos_FIRMATH_Firmados()
    {
        var vm = await LlegarAConfirmarAsync();

        Assert.Equal("Contrato.pdf", vm.NombreDelDocumento);
        Assert.Equal("En Archivos › FIRMATH › Firmados. Tu original sigue igual.", vm.GuardarAyuda);
    }

    [Fact]
    public async Task El_firmado_comprobado_se_entrega_al_guardado_y_Firmado_muestra_el_nombre_que_le_dio_el_telefono()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        _guardado.NombreFinal = "Contrato_firmado (1).pdf";

        await vm.FirmarCommand.ExecuteAsync(null);

        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        var recibido = Assert.Single(_guardado.Recibidos);
        Assert.Equal("Contrato_firmado.pdf", recibido.Nombre);
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(recibido.Bytes)).Integra);
        Assert.Equal("Contrato_firmado (1).pdf", firmado.NombreDelArchivo);
        Assert.Matches(DetalleEnElTelefono(), firmado.Detalle);
    }

    [Fact]
    public async Task Firmado_comparte_y_abre_el_archivo_guardado_en_el_telefono()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.FirmarCommand.ExecuteAsync(null);
        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);

        await firmado.CompartirCommand.ExecuteAsync(null);
        await firmado.AbrirPdfCommand.ExecuteAsync(null);

        Assert.True(firmado.PuedeCompartir);
        Assert.Equal([GuardadoEnTelefonoSimulado.Uri], _compartir.Compartidos);
        Assert.Equal([GuardadoEnTelefonoSimulado.Uri], _e.Lanzador.Abiertos);
    }

    [Fact]
    public async Task Sin_espacio_en_el_telefono_se_explica_en_Confirmar_con_la_salida_Intentar_de_nuevo()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        _guardado.Error = Core.Firma.ErrorDeFirma.SinEspacio;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.Equal("Sin espacio en el teléfono", vm.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, vm.ErrorGravedad);
        Assert.Equal("No hay espacio para guardar el documento firmado. Libera espacio y vuelve a intentarlo.", vm.ErrorFrase);
        Assert.Equal("Intentar de nuevo", vm.ErrorSalida);
        Assert.Equal(string.Empty, vm.Contrasena);
    }

    [Fact]
    public async Task Intentar_de_nuevo_quita_el_error_y_vuelve_a_firmar_cuando_hay_espacio()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        _guardado.Error = Core.Firma.ErrorDeFirma.SinEspacio;
        await vm.FirmarCommand.ExecuteAsync(null);

        await vm.SalidaCommand.ExecuteAsync(null);

        Assert.False(vm.HayError);
        Assert.Same(vm, _e.Navegacion.Visible);
        _guardado.Error = null;
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.FirmarCommand.ExecuteAsync(null);
        Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Sin_permiso_para_guardar_en_el_telefono_no_ofrece_elegir_carpeta()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        _guardado.Error = Core.Firma.ErrorDeFirma.SinPermisoParaGuardar;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Equal("Sin permiso para guardar", vm.ErrorPalabra);
        Assert.Equal("Intentar de nuevo", vm.ErrorSalida);
    }

    [Fact]
    public async Task Cancelar_en_Confirmar_vuelve_a_la_Mesa_aunque_se_pasara_por_Importar()
    {
        await _e.Navegacion.IniciarAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var importar = Assert.IsType<Importar.ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await importar.AbrirArchivoAsync(_e.Certificado());
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        var vm = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);

        await vm.CancelarCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.False(_e.Navegacion.PuedeVolver);
    }
}
