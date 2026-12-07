// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

public sealed class ImportarCertificadoViewModelTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private ImportarCertificadoViewModel Importar() => _e.Crear<ImportarCertificadoViewModel>();

    [Fact]
    public void La_pantalla_inicial_muestra_los_textos_del_diseno_y_no_deja_continuar()
    {
        var vm = Importar();

        Assert.Equal("Configuración inicial · 1 de 2", vm.Etapa);
        Assert.Equal("Importa tu certificado", vm.Titulo);
        Assert.Equal(
            "Es el archivo .p12 o .pfx que te entregó tu autoridad de certificación. FIRMATH está comprobado con certificados de XETID.",
            vm.Indicacion);
        Assert.Equal("Arrastra aquí tu certificado", vm.ZonaTitulo);
        Assert.Equal("elige el archivo", vm.ZonaElegir);
        Assert.True(vm.MuestraZona);
        Assert.False(vm.MuestraContrasena);
        Assert.False(vm.MuestraTarjeta);
        Assert.False(vm.PuedeContinuar);
        Assert.False(vm.ContinuarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Elegir_el_archivo_pide_la_contrasena_y_Continuar_sigue_inactivo()
    {
        _e.Picker.Certificado = _e.Certificado("maria_perez_softel.p12");
        var vm = Importar();

        await vm.ElegirArchivoCommand.ExecuteAsync(null);

        Assert.True(vm.MuestraContrasena);
        Assert.False(vm.MuestraZona);
        Assert.Equal("maria_perez_softel.p12", vm.NombreDelArchivo);
        Assert.Equal("Escribe la contraseña para abrirlo", vm.PideContrasena);
        Assert.False(vm.AbrirCertificadoCommand.CanExecute(null));
        Assert.False(vm.PuedeContinuar);
    }

    [Fact]
    public async Task Cancelar_el_selector_no_cambia_nada()
    {
        _e.Picker.Certificado = null;
        var vm = Importar();

        await vm.ElegirArchivoCommand.ExecuteAsync(null);

        Assert.True(vm.MuestraZona);
        Assert.False(vm.HayErrorDelArchivo);
    }

    [Fact]
    public async Task Una_contrasena_incorrecta_muestra_el_error_junto_al_campo_y_conserva_el_archivo()
    {
        var vm = Importar();
        await vm.AbrirArchivoAsync(_e.Certificado());
        vm.Contrasena = "no-es-esta";
        Assert.True(vm.AbrirCertificadoCommand.CanExecute(null));

        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.True(vm.HayErrorDeContrasena);
        Assert.Equal("Esa contraseña no abre el certificado. Prueba otra vez.", vm.ErrorDeContrasena);
        Assert.True(vm.MuestraContrasena);
        Assert.Equal("maria.p12", vm.NombreDelArchivo);
        Assert.False(vm.PuedeContinuar);
        Assert.False(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Con_la_contrasena_correcta_muestra_la_tarjeta_Certificado_listo_y_olvida_lo_escrito()
    {
        var vm = Importar();
        await vm.AbrirArchivoAsync(_e.Certificado(hasta: new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero)));
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.True(vm.MuestraTarjeta);
        Assert.Equal("Certificado listo", vm.ListoTitulo);
        Assert.Equal("María Pérez Díaz", vm.Titular);
        Assert.Equal("Emitido por", vm.EtiquetaEmisor);
        Assert.Equal("Autoridad de Certificación de Softel", vm.Emisor);
        Assert.Equal("14 de marzo de 2028", vm.ValidoHasta);
        Assert.Equal("Persona natural", vm.Tipo);
        Assert.True(vm.PuedeContinuar);
        Assert.True(vm.ContinuarCommand.CanExecute(null));
        Assert.Equal(string.Empty, vm.Contrasena);
        Assert.False(vm.HayErrorDeContrasena);
    }

    [Fact]
    public async Task Continuar_deja_el_certificado_solo_en_memoria_sin_contrasena_y_vuelve_a_la_Mesa()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.NavigateTo<ImportarCertificadoViewModel>();
        var vm = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        var ruta = _e.Certificado();
        await vm.AbrirArchivoAsync(ruta);
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        await vm.ContinuarCommand.ExecuteAsync(null);

        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
        Assert.True(_e.Sesion.HayCertificado);
        Assert.Equal("María Pérez Díaz", _e.Sesion.Datos!.Titular);
        Assert.Equal(File.ReadAllBytes(ruta), _e.Sesion.Pkcs12);
    }

    [Fact]
    public async Task Atras_sin_continuar_no_elige_ningun_certificado()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.NavigateTo<ImportarCertificadoViewModel>();
        var vm = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await vm.AbrirArchivoAsync(_e.Certificado());
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        await vm.AtrasCommand.ExecuteAsync(null);

        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
        Assert.False(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Elegir_otro_vuelve_a_la_zona_de_arrastre()
    {
        var vm = Importar();
        await vm.AbrirArchivoAsync(_e.Certificado());

        vm.ElegirOtroCommand.Execute(null);

        Assert.True(vm.MuestraZona);
        Assert.False(vm.MuestraContrasena);
        Assert.Null(vm.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_certificado_vencido_se_explica_en_la_pantalla_y_no_deja_continuar()
    {
        var vm = Importar();
        var ruta = Path.Combine(_e.Entorno.Carpeta, "vencido.p12");
        File.WriteAllBytes(ruta, CertificadosDePrueba.Pkcs12(
            desde: DateTimeOffset.UtcNow.AddYears(-3), hasta: DateTimeOffset.UtcNow.AddYears(-1)));
        await vm.AbrirArchivoAsync(ruta);
        vm.Contrasena = CertificadosDePrueba.Contrasena;

        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.True(vm.HayErrorDelArchivo);
        Assert.Equal(
            "Este certificado ya no sirve para firmar. Elige otro o renuévalo con tu autoridad de certificación.",
            vm.ErrorDelArchivo);
        Assert.False(vm.PuedeContinuar);
    }

    [Fact]
    public async Task Volver_a_escribirla_limpia_la_contrasena_y_pide_el_foco()
    {
        var vm = Importar();
        await vm.AbrirArchivoAsync(_e.Certificado());
        vm.Contrasena = "no-es-esta";
        await vm.AbrirCertificadoCommand.ExecuteAsync(null);
        Assert.Equal("Contraseña incorrecta", vm.ErrorDeContrasenaPalabra);
        Assert.Equal("Volver a escribirla", vm.ErrorDeContrasenaSalida);

        vm.VolverAEscribirContrasenaCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Contrasena);
        Assert.False(vm.HayErrorDeContrasena);
        Assert.True(vm.EnfocarContrasena);
        Assert.True(vm.MuestraContrasena);
    }

    [Fact]
    public async Task Un_archivo_que_no_es_un_certificado_se_explica_en_la_pantalla()
    {
        var vm = Importar();
        var ruta = Path.Combine(_e.Entorno.Carpeta, "no-es.p12");
        File.WriteAllText(ruta, "esto no es un certificado");
        await vm.AbrirArchivoAsync(ruta);
        vm.Contrasena = "lo-que-sea";

        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.True(vm.HayErrorDelArchivo);
        Assert.Equal(
            "No pudimos leer este archivo. Elige el .p12 o .pfx que te entregó tu autoridad de certificación.",
            vm.ErrorDelArchivo);
        Assert.False(vm.HayErrorDeContrasena);
    }

    [Fact]
    public async Task Un_certificado_vencido_sale_con_titulo_y_con_Elegir_otro_certificado_que_abre_el_selector()
    {
        var vm = Importar();
        var ruta = Path.Combine(_e.Entorno.Carpeta, "vencido.p12");
        File.WriteAllBytes(ruta, CertificadosDePrueba.Pkcs12(
            desde: DateTimeOffset.UtcNow.AddYears(-3), hasta: DateTimeOffset.UtcNow.AddYears(-1)));
        await vm.AbrirArchivoAsync(ruta);
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.AbrirCertificadoCommand.ExecuteAsync(null);
        Assert.Equal("Certificado vencido o revocado", vm.ErrorDelArchivoPalabra);
        Assert.Equal("Elegir otro certificado", vm.ErrorDelArchivoSalida);

        _e.Picker.Certificado = _e.Certificado("otro.p12");
        await vm.SalidaDelArchivoCommand.ExecuteAsync(null);

        Assert.Equal("otro.p12", vm.NombreDelArchivo);
        Assert.False(vm.HayErrorDelArchivo);
        Assert.True(vm.MuestraContrasena);
    }

    [Fact]
    public async Task Un_archivo_que_no_es_un_certificado_tambien_ofrece_Elegir_otro_certificado()
    {
        var vm = Importar();
        var ruta = Path.Combine(_e.Entorno.Carpeta, "no-es.p12");
        File.WriteAllText(ruta, "esto no es un certificado");
        await vm.AbrirArchivoAsync(ruta);
        vm.Contrasena = "lo-que-sea";

        await vm.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.Equal("Archivo no válido", vm.ErrorDelArchivoPalabra);
        Assert.Equal("Elegir otro certificado", vm.ErrorDelArchivoSalida);
    }

    /// <summary>Importa un certificado como lo hace el usuario, con la casilla de recordar dada, y pulsa Continuar.</summary>
    private async Task ImportCertificateAsync(string fileName, string subject, bool remember)
    {
        var vm = Importar();
        await vm.AbrirArchivoAsync(_e.Certificado(fileName, subject));
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.AbrirCertificadoCommand.ExecuteAsync(null);
        vm.Recordar = remember;
        await vm.ContinuarCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Importing_a_second_remembered_certificate_keeps_the_default_in_the_session()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportCertificateAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", remember: true);
        var thumbprintOfA = _e.Sesion.Datos!.Huella;
        var pkcs12OfA = _e.Sesion.Pkcs12;

        await ImportCertificateAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", remember: true);

        Assert.Equal(thumbprintOfA, _e.Sesion.Datos!.Huella);
        Assert.Equal(pkcs12OfA, _e.Sesion.Pkcs12);
        var saved = _e.Almacen.Listar();
        Assert.Equal(2, saved.Count);
        Assert.True(saved.Single(g => g.Datos.Titular == "María Pérez Díaz").Predeterminado);
        Assert.False(saved.Single(g => g.Datos.Titular == "Ana Gómez Ruiz").Predeterminado);
    }

    [Fact]
    public async Task Importing_a_second_certificate_without_remembering_it_puts_it_in_the_session()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportCertificateAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", remember: true);

        await ImportCertificateAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", remember: false);

        Assert.Equal("Ana Gómez Ruiz", _e.Sesion.Datos!.Titular);
        Assert.Single(_e.Almacen.Listar());
    }

    [Fact]
    public async Task Importing_with_an_explicit_switch_makes_the_new_certificate_the_default()
    {
        await _e.Navegacion.IniciarAsync();
        await ImportCertificateAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", remember: true);
        await _e.Navegacion.NavigateTo<ImportarCertificadoViewModel>(new CertificateSwitchRequest(new PdfParaFirmar(_e.Entorno.Pdf())));
        var vm = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        await vm.AbrirArchivoAsync(_e.Certificado("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU"));
        vm.Contrasena = CertificadosDePrueba.Contrasena;
        await vm.AbrirCertificadoCommand.ExecuteAsync(null);
        vm.Recordar = true;

        await vm.ContinuarCommand.ExecuteAsync(null);

        Assert.Equal("Ana Gómez Ruiz", _e.Sesion.Datos!.Titular);
        Assert.Equal("Ana Gómez Ruiz", _e.Crear<GestionarCertificados>().Predeterminado()!.Datos.Titular);
    }

    [Fact]
    public async Task Importing_a_remembered_certificate_when_none_was_remembered_makes_it_the_default_in_the_session()
    {
        await _e.Navegacion.IniciarAsync();

        await ImportCertificateAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", remember: true);

        Assert.Equal("Ana Gómez Ruiz", _e.Sesion.Datos!.Titular);
        var savedCertificate = Assert.Single(_e.Almacen.Listar());
        Assert.True(savedCertificate.Predeterminado);
    }

    [Fact]
    public async Task Importing_a_remembered_certificate_when_the_default_is_expired_makes_it_the_default_in_the_session()
    {
        await _e.Navegacion.IniciarAsync();
        var expiredCertificate = new DatosDelCertificado(
            "María Pérez Díaz", "Segurmática", TipoDeTitular.PersonaNatural,
            new DateTimeOffset(2024, 6, 30, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2025, 6, 30, 12, 0, 0, TimeSpan.Zero), "VENCIDO", "01");
        _e.Almacen.Guardar(new CertificadoGuardado(expiredCertificate, CertificadosDePrueba.Pkcs12(
            desde: new DateTimeOffset(2024, 6, 30, 12, 0, 0, TimeSpan.Zero), hasta: new DateTimeOffset(2025, 6, 30, 12, 0, 0, TimeSpan.Zero)), Predeterminado: true));

        await ImportCertificateAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", remember: true);

        Assert.Equal("Ana Gómez Ruiz", _e.Sesion.Datos!.Titular);
        Assert.Equal(2, _e.Almacen.Listar().Count);
        Assert.True(_e.Almacen.Listar().Single(g => g.Datos.Titular == "Ana Gómez Ruiz").Predeterminado);
        Assert.False(_e.Almacen.Listar().Single(g => g.Datos.Titular == "María Pérez Díaz").Predeterminado);
    }
}
