// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>S3: la pantalla Mis certificados y «Elegir otro» en Confirmar.</summary>
public sealed class MisCertificadosTests : IDisposable
{
    private static readonly DateTimeOffset Marzo2028 = new(2028, 3, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task RecordarAsync(string nombre, string sujeto, DateTimeOffset hasta)
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        await importar.AbrirArchivoAsync(_e.Certificado(nombre, sujeto, hasta));
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
    }

    private async Task<CertificadosViewModel> AbrirAsync(string? pdf = null)
    {
        await _e.Navegacion.NavigateTo<CertificadosViewModel>(pdf);
        return Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Muestra_los_textos_del_diseno()
    {
        await _e.Navegacion.IniciarAsync();
        var vm = await AbrirAsync();

        Assert.Equal("Mis certificados", vm.Titulo);
        Assert.Equal("Guardados cifrados con tu cuenta de Windows. Las contraseñas nunca se guardan.", vm.Indicacion);
        Assert.Equal("Volver a Firmar", vm.VolverTexto);
        Assert.Equal("Añadir certificado", vm.AnadirTexto);
        Assert.Equal("Predeterminado", vm.PredeterminadoTexto);
        Assert.Equal("Usar por defecto", vm.UsarPorDefectoTexto);
        Assert.Equal("Quitar", vm.QuitarTexto);
        Assert.False(vm.HayCertificados);
    }

    [Fact]
    public async Task Cada_certificado_muestra_titular_tipo_autoridad_y_estado_con_la_frase_del_diseno()
    {
        await _e.Navegacion.IniciarAsync();
        var vence = DateTimeOffset.UtcNow.AddDays(12);
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await RecordarAsync("athendat.p12", "CN=ATHENDAT S.R.L., O=ATHENDAT S.R.L., C=CU", vence);

        var vm = await AbrirAsync();

        var maria = vm.Certificados.Single(c => c.Titular == "María Pérez Díaz");
        Assert.Equal("Persona natural · Emitido por Autoridad de Certificación de Softel", maria.TipoYEmisor);
        Assert.Equal("Vigente", maria.Palabra);
        Assert.Equal("Válido hasta el 14 de marzo de 2028.", maria.Texto);
        Assert.True(maria.Predeterminado);
        Assert.False(maria.PuedeUsarPorDefecto);

        var athendat = vm.Certificados.Single(c => c.Titular == "ATHENDAT S.R.L.");
        Assert.Equal("Persona jurídica · Emitido por Autoridad de Certificación de Softel", athendat.TipoYEmisor);
        Assert.Equal("Vence pronto", athendat.Palabra);
        Assert.StartsWith("Tu certificado vence el ", athendat.Texto, StringComparison.Ordinal);
        Assert.EndsWith(" Renuévalo antes para seguir firmando.", athendat.Texto, StringComparison.Ordinal);
        Assert.True(athendat.EsAmbar);
        Assert.True(athendat.PuedeUsarPorDefecto);
        Assert.False(athendat.Predeterminado);
    }

    [Fact]
    public async Task Usar_por_defecto_cambia_el_predeterminado_y_el_certificado_con_el_que_se_firma()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await RecordarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();

        vm.Certificados.Single(c => c.Titular == "Ana Gómez Ruiz").UsarPorDefectoCommand.Execute(null);

        Assert.True(vm.Certificados.Single(c => c.Titular == "Ana Gómez Ruiz").Predeterminado);
        Assert.False(vm.Certificados.Single(c => c.Titular == "María Pérez Díaz").Predeterminado);
        Assert.Equal("Ana Gómez Ruiz", _e.Sesion.Datos!.Titular);
    }

    [Fact]
    public async Task Un_certificado_vencido_dice_que_ya_no_sirve_y_no_ofrece_usarlo_por_defecto()
    {
        await _e.Navegacion.IniciarAsync();
        var datos = new Firmath.Core.Certificados.DatosDelCertificado(
            "María Pérez Díaz", "Segurmática", Firmath.Core.Certificados.TipoDeTitular.PersonaNatural,
            new DateTimeOffset(2024, 6, 30, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 6, 30, 12, 0, 0, TimeSpan.Zero), "VENCIDO", "01");
        _e.Almacen.Guardar(new Firmath.Core.Certificados.CertificadoGuardado(datos, [1], false));

        var vm = await AbrirAsync();

        var c = Assert.Single(vm.Certificados);
        Assert.Equal("Vencido", c.Palabra);
        Assert.Equal("Venció el 30 de junio de 2025. Ya no sirve para firmar; puedes quitarlo.", c.Texto);
        Assert.True(c.EsVencido);
        Assert.False(c.PuedeUsarPorDefecto);
    }

    [Fact]
    public async Task Quitar_pide_confirmacion_y_no_borra_nada_hasta_confirmar()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();
        var certificado = vm.Certificados.Single();

        certificado.QuitarCommand.Execute(null);

        Assert.True(certificado.EnConfirmacion);
        Assert.Single(vm.Certificados);
        Assert.Single(_e.Almacen.Listar());
        Assert.True(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Cancelar_cierra_la_confirmacion_sin_borrar_nada()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();
        var certificado = vm.Certificados.Single();
        certificado.QuitarCommand.Execute(null);

        certificado.CancelarQuitarCommand.Execute(null);

        Assert.False(certificado.EnConfirmacion);
        Assert.Single(vm.Certificados);
        Assert.Single(_e.Almacen.Listar());
        Assert.True(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Usar_por_defecto_en_otra_fila_cierra_la_confirmacion_y_Atras_ya_no_la_consume()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await RecordarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();
        vm.Certificados.Single(c => c.Titular == "María Pérez Díaz").QuitarCommand.Execute(null);

        vm.Certificados.Single(c => c.Titular == "Ana Gómez Ruiz").UsarPorDefectoCommand.Execute(null);

        Assert.All(vm.Certificados, c => Assert.False(c.EnConfirmacion));
        Assert.False(vm.AlPulsarAtras());
    }

    [Fact]
    public async Task Si_el_almacen_falla_al_confirmar_la_fila_sale_de_la_confirmacion_y_Atras_no_la_consume()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        using var roto = new Escenario(almacen: new AlmacenQueFalla(_e.Almacen));
        await roto.Navegacion.IniciarAsync();
        await roto.Navegacion.NavigateTo<CertificadosViewModel>();
        var vm = Assert.IsType<CertificadosViewModel>(roto.Navegacion.Visible);
        var fila = vm.Certificados.Single();
        fila.QuitarCommand.Execute(null);

        fila.ConfirmarQuitarCommand.Execute(null);

        Assert.True(vm.HayError);
        Assert.False(fila.EnConfirmacion);
        Assert.False(vm.AlPulsarAtras());
    }

    [Fact]
    public async Task Solo_una_fila_puede_estar_en_confirmacion_y_pedir_otra_cierra_la_anterior()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await RecordarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();
        var maria = vm.Certificados.Single(c => c.Titular == "María Pérez Díaz");
        var ana = vm.Certificados.Single(c => c.Titular == "Ana Gómez Ruiz");

        maria.QuitarCommand.Execute(null);
        ana.QuitarCommand.Execute(null);

        Assert.False(maria.EnConfirmacion);
        Assert.True(ana.EnConfirmacion);
    }

    [Fact]
    public async Task La_confirmacion_nombra_el_certificado_con_su_vencimiento_y_explica_como_volver_a_usarlo()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();

        vm.Certificados.Single().QuitarCommand.Execute(null);

        Assert.Equal(
            "¿Quitar el certificado de María Pérez Díaz, que vence el 14 de marzo de 2028? Para volver a usarlo tendrás que importarlo de nuevo con su archivo .p12 o .pfx y su contraseña.",
            vm.Certificados.Single().ConfirmarQuitarTexto);
        Assert.Equal("Cancelar", vm.Certificados.Single().CancelarTexto);
    }

    [Fact]
    public async Task La_confirmacion_de_un_certificado_vencido_dice_que_vencio()
    {
        await _e.Navegacion.IniciarAsync();
        var datos = new Firmath.Core.Certificados.DatosDelCertificado(
            "María Pérez Díaz", "Segurmática", Firmath.Core.Certificados.TipoDeTitular.PersonaNatural,
            new DateTimeOffset(2024, 6, 30, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 6, 30, 12, 0, 0, TimeSpan.Zero), "VENCIDO", "01");
        _e.Almacen.Guardar(new Firmath.Core.Certificados.CertificadoGuardado(datos, [1], false));
        var vm = await AbrirAsync();

        vm.Certificados.Single().QuitarCommand.Execute(null);

        Assert.Equal(
            "¿Quitar el certificado de María Pérez Díaz, que venció el 30 de junio de 2025? Para volver a usarlo tendrás que importarlo de nuevo con su archivo .p12 o .pfx y su contraseña.",
            vm.Certificados.Single().ConfirmarQuitarTexto);
    }

    [Fact]
    public async Task Quitar_borra_el_certificado_y_si_era_el_de_la_sesion_deja_de_usarse_para_firmar()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();

        vm.Certificados.Single().QuitarCommand.Execute(null);
        vm.Certificados.Single().ConfirmarQuitarCommand.Execute(null);

        Assert.Empty(vm.Certificados);
        Assert.False(vm.HayCertificados);
        Assert.Empty(_e.Almacen.Listar());
        Assert.False(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Confirmar_quitar_el_activo_deja_la_Mesa_sin_certificado()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();

        vm.Certificados.Single().QuitarCommand.Execute(null);
        vm.Certificados.Single().ConfirmarQuitarCommand.Execute(null);

        _e.Mesa.Actualizar();
        Assert.Equal(EstadoDeLaTarjeta.SinCertificado, _e.Mesa.Tarjeta.Estado);
    }

    [Fact]
    public async Task Quitar_el_predeterminado_pasa_la_sesion_al_siguiente()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await RecordarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();
        vm.Certificados.Single(c => c.Titular == "María Pérez Díaz").UsarPorDefectoCommand.Execute(null);

        vm.Certificados.Single(c => c.Titular == "María Pérez Díaz").QuitarCommand.Execute(null);
        vm.Certificados.Single(c => c.Titular == "María Pérez Díaz").ConfirmarQuitarCommand.Execute(null);

        Assert.Equal("Ana Gómez Ruiz", Assert.Single(vm.Certificados).Titular);
        Assert.Equal("Ana Gómez Ruiz", _e.Sesion.Datos!.Titular);
    }

    [Fact]
    public async Task Atras_con_una_confirmacion_abierta_la_cierra_sin_salir_ni_borrar()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        var vm = await AbrirAsync();
        vm.Certificados.Single().QuitarCommand.Execute(null);

        Assert.True(_e.Navegacion.ConsumirAtras());

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.False(vm.Certificados.Single().EnConfirmacion);
        Assert.Single(_e.Almacen.Listar());
    }

    [Fact]
    public async Task Atras_sin_confirmacion_abierta_no_lo_consume_y_la_pantalla_sigue_su_curso()
    {
        await _e.Navegacion.IniciarAsync();
        var vm = await AbrirAsync();

        Assert.False(_e.Navegacion.ConsumirAtras());
        Assert.Same(vm, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Anadir_certificado_lleva_a_Importar_y_al_volver_aparece_en_la_lista()
    {
        await _e.Navegacion.IniciarAsync();
        var vm = await AbrirAsync();

        await vm.AnadirCommand.ExecuteAsync(null);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await importar.AbrirArchivoAsync(_e.Certificado("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028));
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        Assert.Same(vm, _e.Navegacion.Visible);
        vm.Actualizar();
        Assert.Equal("María Pérez Díaz", Assert.Single(vm.Certificados).Titular);
    }

    [Fact]
    public async Task Volver_a_Firmar_regresa_a_la_Mesa()
    {
        await _e.Navegacion.IniciarAsync();
        var vm = await AbrirAsync();

        await vm.VolverCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Si_el_almacen_falla_el_error_sale_en_la_pantalla_y_no_se_pierde_nada()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        using var roto = new Escenario(almacen: new AlmacenQueFalla(_e.Almacen));
        await roto.Navegacion.IniciarAsync();
        await roto.Navegacion.NavigateTo<CertificadosViewModel>();
        var vm = Assert.IsType<CertificadosViewModel>(roto.Navegacion.Visible);

        vm.Certificados.Single().QuitarCommand.Execute(null);
        vm.Certificados.Single().ConfirmarQuitarCommand.Execute(null);

        Assert.True(vm.HayError);
        Assert.Equal("No pudimos guardar el cambio. Prueba otra vez.", vm.ErrorFrase);
        Assert.Single(vm.Certificados);
    }

    [Fact]
    public async Task Elegir_otro_en_Confirmar_con_varios_recordados_los_muestra_y_elegir_uno_sigue_con_el_PDF()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await RecordarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", Marzo2028);
        var pdf = _e.Entorno.Pdf("Contrato.pdf");
        await _e.Navegacion.NavigateTo<ConfirmarViewModel>(pdf);
        var confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);

        await confirmar.ElegirOtroCertificadoCommand.ExecuteAsync(null);

        var lista = Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
        lista.Certificados.Single(c => c.Titular == "Ana Gómez Ruiz").UsarPorDefectoCommand.Execute(null);
        var otra = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);
        Assert.Contains("Ana Gómez Ruiz", otra.CertificadoLinea, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Elegir_otro_en_Confirmar_con_un_solo_certificado_lleva_a_importar_otro()
    {
        await _e.Navegacion.IniciarAsync();
        await RecordarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", Marzo2028);
        await _e.Navegacion.NavigateTo<ConfirmarViewModel>(_e.Entorno.Pdf());
        var confirmar = Assert.IsType<ConfirmarViewModel>(_e.Navegacion.Visible);

        await confirmar.ElegirOtroCertificadoCommand.ExecuteAsync(null);

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    private sealed class AlmacenQueFalla(Firmath.Core.Certificados.ICertificateStore real) : Firmath.Core.Certificados.ICertificateStore
    {
        public IReadOnlyList<Firmath.Core.Certificados.CertificadoGuardado> Listar() => real.Listar();

        public void Guardar(Firmath.Core.Certificados.CertificadoGuardado certificado) => throw new IOException("sin permiso");

        public void Quitar(string huella) => throw new UnauthorizedAccessException();
    }
}
