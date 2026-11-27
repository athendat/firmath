// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Bienvenida;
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
/// S3: «Antes de empezar», la aceptación de los textos legales. Se ve antes que nada la primera vez y cuando una versión
/// trae textos nuevos; sin aceptarlos no se llega a la Mesa; al aceptar se guarda la versión y la fecha.
/// </summary>
public sealed class AceptacionTests : IDisposable
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 1, 10, 30, 0, TimeSpan.FromHours(-5));

    private readonly ExploradorSimulado _explorador = new();
    private readonly Escenario _e;

    public AceptacionTests()
    {
        _e = Nuevo(primeraVez: false);
    }

    private Escenario Nuevo(bool primeraVez)
    {
        var e = new Escenario(
            plataforma: s => s.AddSingleton<IShellIntegration>(_explorador), primeraVez: primeraVez, textosAceptados: false);
        e.Reloj.Ahora = Ahora;
        return e;
    }

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Sin_aceptar_los_textos_se_ve_Antes_de_empezar_sobre_la_Mesa()
    {
        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<AceptacionViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], _e.Navegacion.Pila);
        Assert.False(_e.Navegacion.NavegacionPrincipalVisible);
    }

    [Fact]
    public void Antes_de_empezar_usa_los_textos_del_diseno()
    {
        var vm = _e.Crear<AceptacionViewModel>();

        Assert.Equal("Antes de empezar", vm.Titulo);
        Assert.StartsWith("FIRMATH es gratuita y de código abierto.", vm.Cuerpo, StringComparison.Ordinal);
        Assert.Equal("Términos y condiciones", vm.TerminosTexto);
        Assert.Equal("Política de privacidad", vm.PrivacidadTexto);
        Assert.Equal("Descargo de responsabilidad", vm.DescargoTexto);
        Assert.Equal(
            "He leído y acepto los Términos y condiciones, la Política de privacidad y el Descargo de responsabilidad de FIRMATH, versión 1.0.",
            vm.CasillaTexto);
        Assert.Equal("Aceptar y continuar", vm.AceptarTexto);
    }

    [Fact]
    public async Task Aceptar_esta_desactivado_hasta_marcar_la_casilla()
    {
        await _e.Crear<Arranque>().IniciarAsync();
        var vm = Assert.IsType<AceptacionViewModel>(_e.Navegacion.Visible);

        Assert.False(vm.Acepto);
        Assert.False(vm.AceptarCommand.CanExecute(null));

        vm.Acepto = true;

        Assert.True(vm.AceptarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Sin_aceptar_no_se_puede_volver_a_la_Mesa()
    {
        await _e.Crear<Arranque>().IniciarAsync();

        Assert.False(_e.Navegacion.PuedeVolver);
        await _e.Navegacion.VolverAsync();
        await _e.Navegacion.VolverALaMesaAsync();

        Assert.IsType<AceptacionViewModel>(_e.Navegacion.Visible);
        Assert.Null(_e.Aceptacion.Guardada);
    }

    [Fact]
    public async Task Al_aceptar_se_guardan_la_version_y_la_fecha_y_se_sigue_pidiendo_el_certificado()
    {
        await _e.Crear<Arranque>().IniciarAsync();
        var vm = Assert.IsType<AceptacionViewModel>(_e.Navegacion.Visible);

        vm.Acepto = true;
        await vm.AceptarCommand.ExecuteAsync(null);

        Assert.Equal(new AceptacionDeTextos(TextosLegales.Version, Ahora), _e.Aceptacion.Guardada);
        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.DoesNotContain(typeof(AceptacionViewModel), _e.Navegacion.Pila);
    }

    [Fact]
    public async Task La_primera_vez_tras_aceptar_viene_la_Bienvenida()
    {
        using var e = Nuevo(primeraVez: true);
        await e.Crear<Arranque>().IniciarAsync();
        var vm = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);

        vm.Acepto = true;
        await vm.AceptarCommand.ExecuteAsync(null);

        Assert.Equal([typeof(MesaViewModel), typeof(BienvenidaViewModel)], e.Navegacion.Pila);
    }

    [Fact]
    public async Task Con_los_textos_de_esta_version_aceptados_no_se_vuelven_a_pedir()
    {
        _e.Aceptacion.Guardada = new AceptacionDeTextos(TextosLegales.Version, Ahora.AddDays(-30));

        await _e.Crear<Arranque>().IniciarAsync();

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.DoesNotContain(typeof(AceptacionViewModel), _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Con_textos_nuevos_se_vuelven_a_pedir_y_se_avisa_del_cambio()
    {
        _e.Aceptacion.Guardada = new AceptacionDeTextos("0.9", Ahora.AddDays(-90));

        await _e.Crear<Arranque>().IniciarAsync();

        var vm = Assert.IsType<AceptacionViewModel>(_e.Navegacion.Visible);
        Assert.Equal(
            "Actualizamos los textos legales de FIRMATH a la versión 1.0. Para seguir usándola, revísalos y acéptalos.",
            vm.Cuerpo);
    }

    [Fact]
    public async Task Un_PDF_que_llega_sin_aceptar_espera_y_tras_aceptar_se_sigue_con_el()
    {
        await _explorador.FirmarConFirmathAsync(_e.Entorno.Pdf("Contrato.pdf"));
        await _e.Crear<Arranque>().IniciarAsync();
        var vm = Assert.IsType<AceptacionViewModel>(_e.Navegacion.Visible);
        Assert.Equal([typeof(MesaViewModel), typeof(AceptacionViewModel)], _e.Navegacion.Pila);

        vm.Acepto = true;
        await vm.AceptarCommand.ExecuteAsync(null);

        // Sin certificado, el PDF pasa por Importar, como desde la Mesa.
        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        Assert.DoesNotContain(typeof(AceptacionViewModel), _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Los_tres_textos_se_abren_en_firmath_cu()
    {
        var vm = _e.Crear<AceptacionViewModel>();

        await vm.VerTerminosCommand.ExecuteAsync(null);
        await vm.VerPrivacidadCommand.ExecuteAsync(null);
        await vm.VerDescargoCommand.ExecuteAsync(null);

        Assert.Equal(
            [new Uri("https://firmath.cu/#terminos"), new Uri("https://firmath.cu/#privacidad"), new Uri("https://firmath.cu/#descargo")],
            _e.Enlaces.Abiertos);
    }

    [Fact]
    public async Task Si_no_se_puede_guardar_la_aceptacion_vale_para_esta_sesion()
    {
        using var e = new Escenario(
            plataforma: s => s.AddSingleton<IAceptacionStore>(new AceptacionQueNoSeGuarda()), textosAceptados: false);
        await e.Crear<Arranque>().IniciarAsync();
        var vm = Assert.IsType<AceptacionViewModel>(e.Navegacion.Visible);

        vm.Acepto = true;
        await vm.AceptarCommand.ExecuteAsync(null);

        Assert.IsType<ImportarCertificadoViewModel>(e.Navegacion.Visible);
        Assert.True(e.Crear<ControlDeAceptacion>().EstaAceptada);
    }

    [Fact]
    public void La_aceptacion_guardada_se_lee_al_reabrir_la_app_y_un_archivo_danado_cuenta_como_no_aceptado()
    {
        using var entorno = new Entorno();
        var ruta = Path.Combine(entorno.Ruta("datos"), "aceptacion.json");
        var aceptacion = new AceptacionDeTextos(TextosLegales.Version, Ahora);

        Assert.Null(new ArchivoDeAceptacion(ruta).Leer());
        new ArchivoDeAceptacion(ruta).Guardar(aceptacion);
        Assert.Equal(aceptacion, new ArchivoDeAceptacion(ruta).Leer());

        File.WriteAllText(ruta, "{ no es json");
        Assert.Null(new ArchivoDeAceptacion(ruta).Leer());
    }

    [Fact]
    public async Task Acerca_de_en_Ajustes_abre_el_codigo_la_licencia_los_componentes_y_los_textos()
    {
        var ajustes = _e.Crear<AjustesViewModel>();

        Assert.Equal("Acerca de", ajustes.AcercaDeEtiqueta);
        Assert.Contains("AGPL-3.0", ajustes.LicenciaTexto, StringComparison.Ordinal);
        await ajustes.VerCodigoFuenteCommand.ExecuteAsync(null);
        await ajustes.VerLicenciaCommand.ExecuteAsync(null);
        await ajustes.VerComponentesCommand.ExecuteAsync(null);
        await ajustes.VerTextosLegalesCommand.ExecuteAsync(null);

        Assert.Equal(
            [
                new Uri("https://github.com/athendat/firmath"),
                new Uri("https://github.com/athendat/firmath/blob/main/LICENSE"),
                new Uri("https://github.com/athendat/firmath/blob/main/NOTICE"),
                new Uri("https://firmath.cu/#terminos"),
            ],
            _e.Enlaces.Abiertos);
    }

    private sealed class AceptacionQueNoSeGuarda : IAceptacionStore
    {
        public AceptacionDeTextos? Leer() => null;

        public void Guardar(AceptacionDeTextos aceptacion) => throw new IOException("Disco lleno.");
    }
}
