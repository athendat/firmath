// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3: un archivo recibido desde fuera de la app (Compartir, Abrir con o el menú del Explorador). Muchas apps lo envían como application/octet-stream,
/// así que RecibirArchivo lo clasifica por su contenido, no por el nombre ni por el tipo.
/// </summary>
public sealed class RecibirArchivoTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Un_certificado_compartido_abre_Importar_pidiendo_su_contrasena()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("adjunto.bin");
        File.Copy(_e.Certificado(), recibido);

        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.Equal("adjunto.bin", importar.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_certificado_con_longitud_indefinida_compartido_abre_Importar_pidiendo_su_contrasena()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("adjunto.bin");
        File.WriteAllBytes(recibido, CertificadosDePrueba.CodificadoEnBerIndefinido(File.ReadAllBytes(_e.Certificado())));

        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.Equal("adjunto.bin", importar.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_certificado_con_longitud_indefinida_se_abre_con_su_contrasena_y_queda_listo()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("adjunto.bin");
        File.WriteAllBytes(recibido, CertificadosDePrueba.CodificadoEnBerIndefinido(File.ReadAllBytes(_e.Certificado())));
        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);

        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.Equal(FaseDeImportacion.Listo, importar.Fase);
    }

    [Fact]
    public async Task Un_certificado_en_BER_como_lo_escriben_las_herramientas_compartido_abre_Importar_pidiendo_su_contrasena()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("adjunto.bin");
        File.WriteAllBytes(recibido, CertificadosDePrueba.EnBerComoLoEscribenLasHerramientas(File.ReadAllBytes(_e.Certificado())));

        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.Equal("adjunto.bin", importar.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_certificado_en_BER_como_lo_escriben_las_herramientas_con_su_contrasena_queda_listo_con_su_titular()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("adjunto.bin");
        File.WriteAllBytes(recibido, CertificadosDePrueba.EnBerComoLoEscribenLasHerramientas(File.ReadAllBytes(_e.Certificado())));
        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);

        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.Equal(FaseDeImportacion.Listo, importar.Fase);
        Assert.False(importar.HayErrorDelArchivo);
        Assert.Equal("María Pérez Díaz", importar.Titular);
    }

    [Fact]
    public async Task Un_certificado_en_BER_como_lo_escriben_las_herramientas_con_otra_contrasena_dice_que_es_incorrecta()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("adjunto.bin");
        File.WriteAllBytes(recibido, CertificadosDePrueba.EnBerComoLoEscribenLasHerramientas(File.ReadAllBytes(_e.Certificado())));
        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);

        importar.Contrasena = "otra-contrasena";
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.True(importar.HayErrorDeContrasena);
        Assert.Equal(Textos.Contrasena_Incorrecta, importar.ErrorDeContrasena);
        Assert.False(importar.HayErrorDelArchivo);
    }

    [Fact]
    public async Task Un_certificado_con_longitud_indefinida_que_no_se_puede_leer_se_explica_en_Importar_como_archivo_no_valido()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("roto.bin");
        // Cabecera BER de PKCS#12 válida, pero el contenido no es un PKCS#12.
        File.WriteAllBytes(recibido, [0x30, 0x80, 0x02, 0x01, 0x03, 0x30, 0x80, 0x04, 0x03, 0xAA, 0xBB, 0xCC, 0x00, 0x00]);
        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);

        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.True(importar.HayErrorDelArchivo);
        Assert.Equal("Archivo no válido", importar.ErrorDelArchivoPalabra);
        Assert.Same(importar, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Un_certificado_recibido_antes_de_aceptar_los_textos_espera_y_al_aceptar_abre_Importar()
    {
        using var e = new Escenario(textosAceptados: false);
        await e.Navegacion.IniciarAsync();
        var recibido = e.Entorno.Ruta("adjunto.bin");
        File.Copy(e.Certificado(), recibido);

        await e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        var aceptacion = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], e.Navegacion.Pila);

        aceptacion.Acepto = true;
        await aceptacion.AceptarCommand.ExecuteAsync(null);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.Equal("adjunto.bin", importar.NombreDelArchivo);
    }

    [Fact]
    public async Task Con_un_predeterminado_recordado_al_aceptar_los_textos_la_Mesa_queda_con_el_elegido()
    {
        using var e = new Escenario(textosAceptados: false);
        e.Almacen.Guardar(new Firmath.Core.Certificados.CertificadoGuardado(
            new Firmath.Core.Certificados.DatosDelCertificado(
                "María Pérez Díaz", "Softel", Firmath.Core.Certificados.TipoDeTitular.PersonaNatural,
                new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2099, 1, 1, 0, 0, 0, TimeSpan.Zero), "VIGENTE", "01"),
            [1], Predeterminado: true));
        await e.Crear<Arranque>().IniciarAsync();

        await e.Crear<RecibirArchivo>().RecibirAsync(e.Certificado());
        var aceptacion = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);
        aceptacion.Acepto = true;
        await aceptacion.AceptarCommand.ExecuteAsync(null);
        Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);

        await e.Navegacion.VolverAsync();

        Assert.IsType<MesaViewModel>(e.Navegacion.Visible);
        Assert.True(e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Un_certificado_recibido_la_primera_vez_se_apila_sobre_la_Mesa_y_no_sobre_la_Bienvenida()
    {
        using var e = new Escenario(primeraVez: true);
        await e.Crear<Arranque>().IniciarAsync();
        Assert.Equal([typeof(MesaViewModel), typeof(BienvenidaViewModel)], e.Navegacion.Pila);

        await e.Crear<RecibirArchivo>().RecibirAsync(e.Certificado());

        Assert.Equal([typeof(MesaViewModel), typeof(ImportarCertificadoViewModel)], e.Navegacion.Pila);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
    }

    [Fact]
    public async Task Un_certificado_que_llega_con_Antes_de_empezar_abierta_no_se_apila_y_al_aceptar_abre_Importar()
    {
        using var e = new Escenario(textosAceptados: false);
        await e.Crear<Arranque>().IniciarAsync();
        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], e.Navegacion.Pila);

        await e.Crear<RecibirArchivo>().RecibirAsync(e.Certificado());

        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], e.Navegacion.Pila);
        var aceptacion = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);

        aceptacion.Acepto = true;
        await aceptacion.AceptarCommand.ExecuteAsync(null);

        Assert.Equal([typeof(MesaViewModel), typeof(ImportarCertificadoViewModel)], e.Navegacion.Pila);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
    }

    [Fact]
    public async Task Un_PDF_que_llega_con_Antes_de_empezar_abierta_no_se_apila_y_al_aceptar_sigue_con_el()
    {
        using var e = new Escenario(textosAceptados: false);
        await e.Crear<Arranque>().IniciarAsync();

        await e.Crear<RecibirArchivo>().RecibirAsync(e.Entorno.Pdf("Contrato.pdf"));

        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], e.Navegacion.Pila);
        var aceptacion = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);

        aceptacion.Acepto = true;
        await aceptacion.AceptarCommand.ExecuteAsync(null);

        // Sin certificado, el PDF pasa por Importar; «Antes de empezar» ya no está en la pila.
        Assert.Equal([typeof(MesaViewModel), typeof(ImportarCertificadoViewModel)], e.Navegacion.Pila);
    }

    [Fact]
    public async Task Un_certificado_recibido_la_primera_vez_acaba_en_Importar_y_despues_crea_la_firma()
    {
        using var e = new Escenario(primeraVez: true);
        await e.Navegacion.IniciarAsync();
        var recibido = e.Entorno.Ruta("adjunto.bin");
        File.Copy(e.Certificado(), recibido);

        await e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        await importar.ContinuarCommand.ExecuteAsync(null);

        Assert.IsType<CrearFirmaViewModel>(e.Navegacion.Visible);
    }

    [Fact]
    public async Task Tras_importar_un_certificado_compartido_se_vuelve_a_la_Mesa_con_el_certificado_elegido()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Crear<RecibirArchivo>().RecibirAsync(_e.Certificado());
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        await importar.ContinuarCommand.ExecuteAsync(null);

        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.True(_e.Sesion.HayCertificado);
    }

    [Fact]
    public async Task Un_PDF_compartido_sin_extension_sigue_el_camino_de_Abrir_PDF()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        var recibido = _e.Entorno.Ruta("documento");
        File.Copy(_e.Entorno.Pdf("Contrato.pdf"), recibido);

        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Un_certificado_que_llega_del_shell_se_recibe_por_la_entrada_unica()
    {
        var explorador = new ExploradorSimulado();
        using var e = new Escenario(plataforma: s => s.AddSingleton<IShellIntegration>(explorador));
        await explorador.FirmarConFirmathAsync(e.Certificado());

        await e.Crear<Arranque>().IniciarAsync();

        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.False(e.Mesa.HayError);
    }

    [Fact]
    public async Task Un_certificado_que_llega_del_shell_con_la_app_abierta_abre_Importar_con_su_nombre()
    {
        var explorador = new ExploradorSimulado();
        using var e = new Escenario(plataforma: s => s.AddSingleton<IShellIntegration>(explorador));
        await e.Crear<Arranque>().IniciarAsync();
        var certificado = e.Entorno.Ruta("Certificado de Juan.p12");
        File.Copy(e.Certificado(), certificado);

        await explorador.FirmarConFirmathAsync(certificado);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.Equal("Certificado de Juan.p12", importar.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_certificado_que_llega_del_shell_antes_de_aceptar_los_textos_espera_en_Antes_de_empezar()
    {
        var explorador = new ExploradorSimulado();
        using var e = new Escenario(plataforma: s => s.AddSingleton<IShellIntegration>(explorador), textosAceptados: false);
        await explorador.FirmarConFirmathAsync(e.Certificado());

        await e.Crear<Arranque>().IniciarAsync();

        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], e.Navegacion.Pila);
        var aceptacion = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);

        aceptacion.Acepto = true;
        await aceptacion.AceptarCommand.ExecuteAsync(null);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.Equal(FaseDeImportacion.EscribirContrasena, importar.Fase);
        Assert.Equal(Path.GetFileName(e.Certificado()), importar.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_PDF_recibido_sin_aceptar_los_textos_espera_y_tras_aceptar_se_sigue_con_el()
    {
        using var e = new Escenario(textosAceptados: false);
        await e.Navegacion.IniciarAsync();

        await e.Crear<RecibirArchivo>().RecibirAsync(e.Entorno.Pdf("Contrato.pdf"));

        var aceptacion = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);
        aceptacion.Acepto = true;
        await aceptacion.AceptarCommand.ExecuteAsync(null);

        // Sin certificado, el PDF pasa por Importar, como desde la Mesa.
        Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.DoesNotContain(typeof(AceptacionViewModel), e.Navegacion.Pila);
    }

    [Fact]
    public async Task Un_PDF_recibido_la_primera_vez_espera_en_la_Bienvenida()
    {
        using var e = new Escenario(primeraVez: true);
        await e.Navegacion.IniciarAsync();

        await e.Crear<RecibirArchivo>().RecibirAsync(e.Entorno.Pdf("Contrato.pdf"));

        Assert.IsType<BienvenidaViewModel>(e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(BienvenidaViewModel)], e.Navegacion.Pila);
    }

    [Fact]
    public async Task Un_archivo_que_no_es_un_certificado_ni_un_PDF_se_explica_en_la_Mesa()
    {
        await _e.Navegacion.IniciarAsync();
        var recibido = _e.Entorno.Ruta("foto.jpg");
        File.WriteAllBytes(recibido, [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10]);

        await _e.Crear<RecibirArchivo>().RecibirAsync(recibido);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.True(_e.Mesa.HayError);
        Assert.Equal("Conviértelo a PDF y ábrelo aquí", _e.Mesa.ErrorFrase);
    }

    [Fact]
    public async Task Un_archivo_recibido_que_no_se_puede_leer_se_explica_en_la_Mesa_con_salida_para_elegirlo()
    {
        await _e.Navegacion.IniciarAsync();

        await _e.Crear<RecibirArchivo>().NoSePudoLeerAsync();

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.True(_e.Mesa.HayError);
        Assert.Equal("Archivo no leído", _e.Mesa.ErrorPalabra);
        Assert.Equal(GravedadDeError.Error, _e.Mesa.ErrorGravedad);
        Assert.Equal("No pudimos leer el archivo que recibiste. Si es un PDF, ábrelo desde aquí; si es tu certificado, impórtalo en Mis certificados.", _e.Mesa.ErrorFrase);
        Assert.Equal("Elegir otro PDF", _e.Mesa.ErrorSalida);
    }

    [Fact]
    public async Task Un_archivo_que_no_se_puede_leer_con_Antes_de_empezar_abierta_no_navega_ni_deja_error_en_la_Mesa()
    {
        using var e = new Escenario(textosAceptados: false);
        await e.Crear<Arranque>().IniciarAsync();

        await e.Crear<RecibirArchivo>().NoSePudoLeerAsync();

        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], e.Navegacion.Pila);
        Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);
        Assert.False(e.Mesa.HayError);
    }
}
