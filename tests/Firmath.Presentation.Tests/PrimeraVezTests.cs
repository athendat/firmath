// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>S3: la Bienvenida solo la primera vez y el flujo Bienvenida → Importar → Crear → Mesa.</summary>
public sealed class PrimeraVezTests : IDisposable
{
    private readonly Escenario _e = new(primeraVez: true);

    public void Dispose() => _e.Dispose();

    [Fact]
    public void La_Bienvenida_usa_los_textos_exactos_del_diseno()
    {
        var vm = _e.Crear<BienvenidaViewModel>();

        Assert.Equal("Bienvenida", vm.Etiqueta);
        Assert.Equal("Tu firma, con validez legal, en tres pasos.", vm.Titulo);
        Assert.Equal(
            "Abre un PDF, coloca tu firma y fírmalo con tu certificado cubano. Todo pasa en tu PC, sin conexión.",
            vm.Cuerpo);
        Assert.Equal("Qué necesitas", vm.QueNecesitas);
        Assert.Equal("Tu certificado digital, en un archivo .p12 o .pfx", vm.NecesitaCertificado);
        Assert.Equal("La contraseña de ese certificado. No la guardamos.", vm.NecesitaContrasena);
        Assert.Equal("Empezar", vm.EmpezarTexto);
        Assert.Equal("Unos 2 minutos, solo la primera vez", vm.Tiempo);
        Assert.Equal("Contrato de prestación de servicios", vm.DocumentoTitulo);
        Assert.Equal("Por el prestador", vm.DocumentoFirmante);
        Assert.Equal("Nada sale de tu PC. Funciona sin conexión.", vm.PieOffline);
        Assert.Equal("Desarrollado por Athendat", $"{vm.PieDesarrollado} {vm.PieAthendat}");
        Assert.Equal(new Uri("https://athendat.cu"), vm.PieAthendatSitio);
        Assert.Equal("Abrir athendat.cu en el navegador", vm.PieAthendatAyuda);
    }

    [Fact]
    public async Task Sin_certificado_ni_apariencia_se_muestra_la_Bienvenida_sobre_la_Mesa()
    {
        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<BienvenidaViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(BienvenidaViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Con_una_apariencia_guardada_no_hay_Bienvenida_y_se_pide_el_certificado()
    {
        _e.Apariencias.Guardada = Escenario.AparienciaDeEjemplo();

        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.DoesNotContain(typeof(BienvenidaViewModel), _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Con_un_certificado_recordado_se_ve_la_Mesa_sin_Bienvenida()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();

        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task El_flujo_completo_de_la_primera_vez_termina_en_la_Mesa_y_no_repite_la_Bienvenida()
    {
        await _e.Crear<Arranque>().IniciarAsync();

        // Bienvenida → Importar (1 de 2)
        await ((BienvenidaViewModel)_e.Navegacion.Visible!).EmpezarCommand.ExecuteAsync(null);
        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Configuración inicial · 1 de 2", importar.Etapa);
        await importar.AbrirArchivoAsync(_e.Certificado());
        importar.Contrasena = Pruebas.Comun.CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        // Importar → Crear (2 de 2)
        await importar.ContinuarCommand.ExecuteAsync(null);
        var crear = Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Configuración inicial · 2 de 2", crear.Etapa);
        Assert.True(crear.MuestraEtapa);
        Assert.False(crear.GuardarCommand.CanExecute(null));
        crear.IniciarTrazo(10, 20);
        crear.AgregarPunto(30, 40);
        await crear.TerminarTrazoAsync();
        Assert.True(crear.GuardarCommand.CanExecute(null));

        // Crear → Mesa
        await crear.GuardarCommand.ExecuteAsync(null);
        Assert.IsType<MesaViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel)], _e.Navegacion.Pila);
        Assert.NotNull(_e.Apariencias.Guardada);
        Assert.True(_e.Sesion.HayCertificado);

        // La próxima vez, con la app reabierta y sin certificado recordado, ya no hay Bienvenida.
        using var otra = new Escenario();
        otra.Apariencias.Guardada = _e.Apariencias.Guardada;
        await otra.Crear<Arranque>().IniciarAsync();
        Assert.IsType<ImportarCertificadoViewModel>(otra.Navegacion.Visible);
    }

    [Fact]
    public async Task Con_un_PDF_esperando_Importar_sigue_con_el_PDF_y_no_pasa_por_Crear()
    {
        await _e.Crear<Arranque>().IniciarAsync();
        var pdf = _e.Entorno.Pdf();
        await _e.Navegacion.NavigateTo<ImportarCertificadoViewModel>(pdf);
        var importar = (ImportarCertificadoViewModel)_e.Navegacion.Visible!;
        await importar.AbrirArchivoAsync(_e.Certificado());
        importar.Contrasena = Pruebas.Comun.CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        await importar.ContinuarCommand.ExecuteAsync(null);

        Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
    }
}
