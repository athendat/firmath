// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;
using System.Text.RegularExpressions;

using Firmath.Core.Certificados;

using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>S3: Importar → Mesa → Confirmar → Firmado con el Core y el motor reales.</summary>
public sealed partial class FirmarInvisibleTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    [GeneratedRegex(@"^FIRMATH\\Firmados · María Pérez Díaz · \d{2}/\d{2}/\d{4}, \d{2}:\d{2}$")]
    private static partial Regex DetalleDeFirmado();

    private async Task<ConfirmarViewModel> LlegarAConfirmarAsync(string nombrePdf = "Contrato.pdf", string? pdf = null)
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = pdf ?? _e.Entorno.Pdf(nombrePdf);
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return await _e.SeguirSinFirmaVisibleAsync();
    }

    [Fact]
    public async Task Confirmar_muestra_los_textos_del_diseno_y_propone_el_nombre_con_el_sufijo()
    {
        var vm = await LlegarAConfirmarAsync("Contrato.pdf");

        Assert.Equal("Paso 3 de 3", vm.Etapa);
        Assert.Equal("Revisa y firma", vm.Titulo);
        Assert.Equal(
            "Después de firmar, el documento ya no se puede cambiar. Este es el último momento para ajustar algo.",
            vm.Indicacion);
        Assert.Equal("Firmarás Contrato.pdf sin firma visible, con el certificado de María Pérez Díaz.", vm.Resumen);
        Assert.Equal("María Pérez Díaz · Emitido por Autoridad de Certificación de Softel", vm.CertificadoLinea);
        Assert.Matches(@"^Vigente hasta \d{2}/\d{2}/\d{4}$", vm.Vigencia);
        Assert.Equal("Contraseña", vm.ContrasenaEtiqueta);
        Assert.Equal("La contraseña de tu certificado. No la guardamos.", vm.ContrasenaAyuda);
        Assert.Equal("Guardar como", vm.GuardarComoEtiqueta);
        Assert.Equal("Contrato_firmado.pdf", vm.NombreDelFirmado);
        Assert.Equal("En FIRMATH\\Firmados. Tu original sigue igual.", vm.GuardarAyuda);
        Assert.Equal("Firmar documento", vm.TextoDelBoton);
    }

    [Fact]
    public async Task Con_el_archivo_de_ajustes_ilegible_Confirmar_propone_el_nombre_y_la_carpeta_predeterminados()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.AlmacenAjustes.ErrorAlCargar = new UnauthorizedAccessException("No se puede leer ajustes.");
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");

        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var vm = await _e.SeguirSinFirmaVisibleAsync();

        Assert.Equal("Contrato_firmado.pdf", vm.NombreDelFirmado);
        Assert.Equal("En FIRMATH\\Firmados. Tu original sigue igual.", vm.GuardarAyuda);
    }

    [Fact]
    public async Task Con_el_archivo_de_ajustes_ilegible_al_firmar_se_guarda_con_los_predeterminados()
    {
        var confirmar = await LlegarAConfirmarAsync("Contrato.pdf");
        _e.AlmacenAjustes.ErrorAlCargar = new UnauthorizedAccessException("No se puede leer ajustes.");
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;

        await confirmar.FirmarCommand.ExecuteAsync(null);

        Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Firmar_solo_esta_activo_con_contrasena_y_un_nombre_valido()
    {
        var vm = await LlegarAConfirmarAsync();
        Assert.False(vm.PuedeFirmar);
        Assert.False(vm.FirmarCommand.CanExecute(null));

        vm.Contrasena = CertificadosDePrueba.Contrasena;
        Assert.True(vm.PuedeFirmar);
        Assert.True(vm.FirmarCommand.CanExecute(null));

        vm.NombreDelFirmado = "  ";
        Assert.False(vm.PuedeFirmar);

        vm.NombreDelFirmado = "a/b.pdf";
        Assert.False(vm.PuedeFirmar);
    }

    [Fact]
    public async Task El_flujo_completo_firma_sin_tocar_el_original_y_termina_en_Firmado_con_la_pila_vaciada()
    {
        var pdf = _e.Entorno.Pdf("Contrato.pdf");
        var antes = File.ReadAllBytes(pdf);
        var confirmar = await LlegarAConfirmarAsync(pdf: pdf);
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;

        await confirmar.FirmarCommand.ExecuteAsync(null);

        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(FirmadoViewModel)], _e.Navegacion.Pila);
        var destino = Path.Combine(_e.Carpeta, "Contrato_firmado.pdf");
        Assert.True(File.Exists(destino));
        Assert.Equal(antes, File.ReadAllBytes(pdf));
        var resultado = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino)));
        Assert.True(resultado.Integra, resultado.Error);
        Assert.Equal("Firmado.", firmado.Titulo);
        Assert.Equal("Guardamos una copia nueva; tu original sigue igual.", firmado.Garantia);
        Assert.Equal("Contrato_firmado.pdf", firmado.NombreDelArchivo);
        Assert.Matches(DetalleDeFirmado(), firmado.Detalle);
        Assert.Equal("Si cambias algo en el PDF firmado, la firma deja de respaldarlo.", firmado.Nota);
        Assert.True(_e.Dispatcher.Invocaciones > 0);
    }

    [Fact]
    public async Task Mientras_firma_el_boton_dice_Firmando_y_no_se_puede_pulsar_otra_vez()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        var textos = new List<string>();
        var puedeFirmarMientras = new List<bool>();
        vm.PropertyChanged += (_, _) =>
        {
            if (vm.Firmando)
            {
                textos.Add(vm.TextoDelBoton);
                puedeFirmarMientras.Add(vm.PuedeFirmar);
            }
        };

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Contains("Firmando…", textos);
        Assert.All(puedeFirmarMientras, p => Assert.False(p));
        Assert.False(vm.Firmando);
    }

    [Fact]
    public async Task Una_contrasena_incorrecta_muestra_el_error_junto_al_campo_sin_firmar_ni_salir_de_Confirmar()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = "equivocada";

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.True(vm.HayErrorDeContrasena);
        Assert.Equal("Esa contraseña no abre el certificado. Prueba otra vez.", vm.ErrorDeContrasena);
        Assert.False(vm.HayError);
        Assert.False(Directory.Exists(_e.Carpeta) && Directory.GetFiles(_e.Carpeta).Length > 0);
        Assert.False(vm.PuedeFirmar);
    }

    [Fact]
    public async Task Volver_a_escribirla_limpia_la_contrasena_del_certificado_y_pide_el_foco()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = "equivocada";
        await vm.FirmarCommand.ExecuteAsync(null);
        Assert.Equal("Contraseña incorrecta", vm.ErrorDeContrasenaPalabra);
        Assert.Equal("Volver a escribirla", vm.ErrorDeContrasenaSalida);
        Assert.False(vm.EnfocarContrasena);

        vm.VolverAEscribirContrasenaCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Contrasena);
        Assert.False(vm.HayErrorDeContrasena);
        Assert.True(vm.EnfocarContrasena);
        Assert.Same(vm, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task La_contrasena_no_se_conserva_despues_de_firmar()
    {
        var vm = await LlegarAConfirmarAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Equal(string.Empty, vm.Contrasena);
        Assert.DoesNotContain(
            CertificadosDePrueba.Contrasena,
            string.Join('|', _e.Sesion.Datos!.Titular, _e.Sesion.Datos.Emisor, _e.Sesion.Datos.Huella),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Si_el_nombre_ya_existe_guarda_una_copia_con_numero_en_vez_de_sobrescribir()
    {
        var primera = await LlegarAConfirmarAsync("Contrato.pdf");
        primera.Contrasena = CertificadosDePrueba.Contrasena;
        await primera.FirmarCommand.ExecuteAsync(null);
        await _e.Navegacion.VolverALaMesaAsync();
        _e.Picker.Pdf = _e.Entorno.Ruta("Contrato.pdf");
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var segunda = await _e.SeguirSinFirmaVisibleAsync();
        segunda.Contrasena = CertificadosDePrueba.Contrasena;

        await segunda.FirmarCommand.ExecuteAsync(null);

        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Contrato_firmado (2).pdf", firmado.NombreDelArchivo);
        Assert.True(File.Exists(Path.Combine(_e.Carpeta, "Contrato_firmado.pdf")));
    }

    [Fact]
    public async Task Un_PDF_danado_se_explica_en_Confirmar_y_la_salida_lleva_a_la_Mesa()
    {
        // La Mesa ya comprueba que el PDF se abre; aquí se llega a Confirmar directamente para el error de firma.
        var malo = _e.Entorno.Ruta("malo.pdf");
        File.WriteAllText(malo, "esto no es un PDF");
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        await _e.Navegacion.NavigateTo<ConfirmarViewModel>(malo);
        var vm = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.True(vm.HayError);
        Assert.Equal("PDF dañado", vm.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, vm.ErrorGravedad);
        Assert.Equal("No pudimos leer este archivo. Pide una copia nueva a quien te lo envió.", vm.ErrorFrase);
        Assert.Equal("Elegir otro PDF", vm.ErrorSalida);
        Assert.Same(vm, _e.Navegacion.Visible);

        await vm.SalidaCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Un_certificado_vencido_se_explica_y_la_salida_lleva_a_elegir_otro()
    {
        await _e.Navegacion.IniciarAsync();
        var vencido = CertificadosDePrueba.Pkcs12(
            desde: DateTimeOffset.UtcNow.AddYears(-3), hasta: DateTimeOffset.UtcNow.AddYears(-1));
        _e.Sesion.Elegir(vencido, MesaViewModelTests.DatosDe("María Pérez Díaz"));
        _e.Picker.Pdf = _e.Entorno.Pdf();
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var vm = await _e.SeguirSinFirmaVisibleAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Equal("Certificado vencido o revocado", vm.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, vm.ErrorGravedad);
        Assert.Equal(
            "Este certificado ya no sirve para firmar. Elige otro o renuévalo con tu autoridad de certificación.",
            vm.ErrorFrase);
        Assert.Equal("Elegir otro certificado", vm.ErrorSalida);

        await vm.SalidaCommand.ExecuteAsync(null);

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Elegir_otro_certificado_desde_Confirmar_vuelve_a_Confirmar_con_el_nuevo()
    {
        var vm = await LlegarAConfirmarAsync();
        await vm.ElegirOtroCertificadoCommand.ExecuteAsync(null);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await importar.AbrirArchivoAsync(_e.Certificado("ana.p12", "CN=Ana Soto Leal, O=Tecnomática, C=CU"));
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        await importar.ContinuarCommand.ExecuteAsync(null);

        var nuevo = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        Assert.Contains("Ana Soto Leal", nuevo.Resumen, StringComparison.Ordinal);
        Assert.Equal([typeof(MesaViewModel), typeof(Colocar.ColocarViewModel), typeof(ConfirmarViewModel)], _e.Navegacion.Pila);
        Assert.Equal("Ana Soto Leal", _e.Crear<GestionarCertificados>().Predeterminado()!.Datos.Titular);
    }

    [Fact]
    public async Task Choosing_another_certificate_after_an_expired_error_makes_the_imported_one_the_default()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync(_e.Certificado("maria.p12"));
        var expiredCertificate = CertificadosDePrueba.Pkcs12(
            desde: DateTimeOffset.UtcNow.AddYears(-3), hasta: DateTimeOffset.UtcNow.AddYears(-1));
        _e.Sesion.Elegir(expiredCertificate, MesaViewModelTests.DatosDe("María Pérez Díaz"));
        _e.Picker.Pdf = _e.Entorno.Pdf();
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var vm = await _e.SeguirSinFirmaVisibleAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.FirmarCommand.ExecuteAsync(null);
        await vm.SalidaCommand.ExecuteAsync(null);
        var importVm = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await importVm.AbrirArchivoAsync(_e.Certificado("ana.p12", "CN=Ana Soto Leal, O=Tecnomática, C=CU"));
        importVm.Contrasena = CertificadosDePrueba.Contrasena;
        await importVm.AbrirCertificadoCommand.ExecuteAsync(null);
        importVm.Recordar = true;

        await importVm.ContinuarCommand.ExecuteAsync(null);

        Assert.Equal("Ana Soto Leal", _e.Sesion.Datos!.Titular);
        Assert.Equal("Ana Soto Leal", _e.Crear<GestionarCertificados>().Predeterminado()!.Datos.Titular);
    }

    [Fact]
    public async Task Sin_permiso_para_guardar_ofrece_elegir_carpeta_y_firma_en_la_nueva()
    {
        using var e = new Escenario(entorno =>
        {
            // Una carpeta imposible: su padre es un archivo.
            var ocupada = entorno.Ruta("ocupada");
            File.WriteAllText(ocupada, "esto es un archivo, no una carpeta");
            return Path.Combine(ocupada, "Firmados");
        });
        await e.Navegacion.IniciarAsync();
        await e.ElegirCertificadoAsync();
        e.Picker.Pdf = e.Entorno.Pdf();
        await e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        var vm = await e.SeguirSinFirmaVisibleAsync();
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.Equal("Sin permiso para guardar", vm.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, vm.ErrorGravedad);
        Assert.Equal("No podemos guardar en esa carpeta. Elige otra y tu documento firmado irá allí.", vm.ErrorFrase);
        Assert.Equal("Elegir carpeta", vm.ErrorSalida);
        var carpeta = e.Entorno.Ruta("Elegida");
        e.Picker.Carpeta = carpeta;
        await vm.SalidaCommand.ExecuteAsync(null);
        Assert.False(vm.HayError);
        Assert.Equal($"En {carpeta}. Tu original sigue igual.", vm.GuardarAyuda);
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.FirmarCommand.ExecuteAsync(null);

        Assert.True(File.Exists(Path.Combine(carpeta, "original_firmado.pdf")));
    }

    [Fact]
    public async Task Firmado_abre_el_PDF_lo_muestra_en_la_carpeta_y_Firmar_otro_vuelve_a_la_Mesa_sin_camino_de_vuelta_a_Confirmar()
    {
        var confirmar = await LlegarAConfirmarAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);
        var firmado = Assert.IsType<FirmadoViewModel>(_e.Navegacion.Visible);
        var destino = Path.Combine(_e.Carpeta, "Contrato_firmado.pdf");

        await firmado.AbrirPdfCommand.ExecuteAsync(null);
        await firmado.MostrarEnCarpetaCommand.ExecuteAsync(null);

        Assert.Equal([destino], _e.Lanzador.Abiertos);
        Assert.Equal([destino], _e.Lanzador.MostradosEnCarpeta);
        Assert.Equal("Abrir PDF", firmado.AbrirPdfTexto);
        Assert.Equal("Mostrar en la carpeta", firmado.MostrarEnCarpetaTexto);
        Assert.Equal("Firmar otro", firmado.FirmarOtroTexto);

        // Atrás desde Firmado lleva a la Mesa, no a Confirmar.
        Assert.Equal([typeof(MesaViewModel), typeof(FirmadoViewModel)], _e.Navegacion.Pila);
        await firmado.FirmarOtroCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.False(_e.Navegacion.PuedeVolver);
    }

    [Fact]
    public async Task Atras_desde_Firmado_va_a_la_Mesa()
    {
        var confirmar = await LlegarAConfirmarAsync();
        confirmar.Contrasena = CertificadosDePrueba.Contrasena;
        await confirmar.FirmarCommand.ExecuteAsync(null);

        await _e.Navegacion.VolverAsync();

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Atras_en_Confirmar_vuelve_a_Colocar_con_el_certificado_aun_en_memoria()
    {
        var vm = await LlegarAConfirmarAsync();

        await vm.AtrasCommand.ExecuteAsync(null);

        Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
        Assert.True(_e.Sesion.HayCertificado);
    }
}
