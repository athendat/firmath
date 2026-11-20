using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Ventana;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>La ventana abre maximizada la primera vez y después como el usuario la dejó (sin depender de WinUI).</summary>
public sealed class EstadoDeVentanaTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    private static readonly Rectangulo[] DosMonitores =
    [
        new(0, 0, 1920, 1040),
        new(1920, 0, 1280, 960),
    ];

    [Fact]
    public void Sin_estado_guardado_la_ventana_abre_maximizada()
    {
        var plan = PlanDeVentana.Decidir(null, DosMonitores);

        Assert.True(plan.Maximizada);
        Assert.Null(plan.Rectangulo);
    }

    [Fact]
    public void Con_estado_maximizado_abre_maximizada()
    {
        var plan = PlanDeVentana.Decidir(new EstadoDeVentana(Maximizada: true, null), DosMonitores);

        Assert.True(plan.Maximizada);
    }

    [Fact]
    public void Con_tamano_y_posicion_guardados_la_restaura_igual()
    {
        var guardado = new Rectangulo(2000, 100, 900, 600);

        var plan = PlanDeVentana.Decidir(new EstadoDeVentana(Maximizada: false, guardado), DosMonitores);

        Assert.False(plan.Maximizada);
        Assert.Equal(guardado, plan.Rectangulo);
    }

    [Fact]
    public void Si_el_rectangulo_ya_no_cae_en_ningun_monitor_abre_maximizada()
    {
        // Se desconectó el segundo monitor.
        var guardado = new Rectangulo(2000, 100, 900, 600);

        var plan = PlanDeVentana.Decidir(new EstadoDeVentana(false, guardado), [DosMonitores[0]]);

        Assert.True(plan.Maximizada);
        Assert.Null(plan.Rectangulo);
    }

    [Fact]
    public void Un_estado_sin_rectangulo_y_sin_maximizar_abre_maximizada()
    {
        Assert.True(PlanDeVentana.Decidir(new EstadoDeVentana(false, null), DosMonitores).Maximizada);
    }

    [Fact]
    public void El_estado_de_la_ventana_se_guarda_y_se_lee_al_reabrir()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        var estado = new EstadoDeVentana(false, new Rectangulo(10, 20, 800, 600));
        new ArchivoDeAjustes(ruta).Guardar(AjustesDeUsuario.Predeterminados("c") with { Ventana = estado });

        Assert.Equal(estado, new ArchivoDeAjustes(ruta).Cargar("c").Ventana);
    }

    [Fact]
    public void Los_ajustes_guardados_sin_estado_de_ventana_siguen_leyendose()
    {
        var ruta = Path.Combine(_entorno.Ruta("datos"), "ajustes.json");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, """{ "CarpetaDeFirmados": "carpeta", "SufijoDelFirmado": "_x" }""");

        var ajustes = new ArchivoDeAjustes(ruta).Cargar("carpeta");

        Assert.Null(ajustes.Ventana);
        Assert.Equal("_x", ajustes.SufijoDelFirmado);
    }
}
