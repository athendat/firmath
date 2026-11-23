// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Inicio;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Los tiempos del splash, sin WinUI: se ve al menos 2 s, muestra un indicador si la inicialización pasa de 3 s y, si la
/// inicialización falla o no termina, devuelve el error para mostrarlo en la propia capa.
/// </summary>
public sealed class SplashTests
{
    [Fact]
    public async Task Con_una_inicializacion_rapida_el_splash_se_ve_al_menos_2_s()
    {
        var reloj = new EsperasSimuladas();
        var splash = new SplashDeArranque(reloj.Esperar);

        var resultado = splash.EjecutarAsync(() => Task.CompletedTask, () => { });
        reloj.Avanzar(TimeSpan.FromMilliseconds(1999));
        Assert.False(resultado.IsCompleted);

        reloj.Avanzar(TimeSpan.FromMilliseconds(1));
        Assert.Null((await resultado).Error);
    }

    [Fact]
    public async Task Si_la_inicializacion_pasa_de_3_s_aparece_el_indicador_de_progreso()
    {
        var reloj = new EsperasSimuladas();
        var splash = new SplashDeArranque(reloj.Esperar);
        var inicializacion = new TaskCompletionSource();
        var indicador = 0;

        var resultado = splash.EjecutarAsync(() => inicializacion.Task, () => indicador++);
        reloj.Avanzar(TimeSpan.FromMilliseconds(2999));
        Assert.Equal(0, indicador);

        reloj.Avanzar(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, indicador);
        Assert.False(resultado.IsCompleted);

        inicializacion.SetResult();
        Assert.Null((await resultado).Error);
        Assert.Equal(1, indicador);
    }

    [Fact]
    public async Task Si_la_inicializacion_termina_antes_de_3_s_no_aparece_el_indicador()
    {
        var reloj = new EsperasSimuladas();
        var splash = new SplashDeArranque(reloj.Esperar);
        var inicializacion = new TaskCompletionSource();
        var indicador = 0;

        var resultado = splash.EjecutarAsync(() => inicializacion.Task, () => indicador++);
        reloj.Avanzar(TimeSpan.FromMilliseconds(2500));
        inicializacion.SetResult();
        await resultado;
        reloj.Avanzar(TimeSpan.FromSeconds(10));

        Assert.Equal(0, indicador);
    }

    [Fact]
    public async Task Si_la_inicializacion_falla_el_splash_devuelve_el_error_sin_esperar_al_minimo()
    {
        var reloj = new EsperasSimuladas();
        var splash = new SplashDeArranque(reloj.Esperar);

        var resultado = await splash.EjecutarAsync(
            () => Task.FromException(new IOException("No se pudo leer ajustes.json.")), () => { });

        Assert.Equal("FIRMATH no pudo iniciarse. No se pudo leer ajustes.json.", resultado.Error);
    }

    [Fact]
    public async Task Un_fallo_al_empezar_la_inicializacion_tambien_se_devuelve_como_error()
    {
        var reloj = new EsperasSimuladas();
        var splash = new SplashDeArranque(reloj.Esperar);

        var resultado = await splash.EjecutarAsync(() => throw new InvalidOperationException("Sin ventana."), () => { });

        Assert.Equal("FIRMATH no pudo iniciarse. Sin ventana.", resultado.Error);
    }

    [Fact]
    public async Task Si_la_inicializacion_no_termina_el_splash_no_se_queda_colgado_y_devuelve_un_error()
    {
        var reloj = new EsperasSimuladas();
        var splash = new SplashDeArranque(reloj.Esperar);
        var nuncaTermina = new TaskCompletionSource();

        var resultado = splash.EjecutarAsync(() => nuncaTermina.Task, () => { });
        reloj.Avanzar(TimeSpan.FromSeconds(29));
        Assert.False(resultado.IsCompleted);

        reloj.Avanzar(TimeSpan.FromSeconds(1));
        Assert.Equal(
            "FIRMATH está tardando demasiado en iniciarse. Ciérrala y vuelve a abrirla.",
            (await resultado).Error);
    }

    /// <summary>
    /// Esperas que solo terminan cuando la prueba avanza el reloj. Sin contexto de sincronización, lo que sigue a cada espera
    /// corre dentro de <see cref="Avanzar"/>, así que la prueba ve el efecto en cuanto avanza.
    /// </summary>
    private sealed class EsperasSimuladas
    {
        private readonly List<(TimeSpan Fin, TaskCompletionSource Espera)> _pendientes = [];
        private TimeSpan _ahora;

        public EsperasSimuladas() => SynchronizationContext.SetSynchronizationContext(null);

        public Task Esperar(TimeSpan duracion)
        {
            var espera = new TaskCompletionSource(TaskCreationOptions.None);
            _pendientes.Add((_ahora + duracion, espera));
            Vencer();
            return espera.Task;
        }

        public void Avanzar(TimeSpan cuanto)
        {
            _ahora += cuanto;
            Vencer();
        }

        private void Vencer()
        {
            foreach (var p in _pendientes.Where(p => p.Fin <= _ahora).ToList())
            {
                _pendientes.Remove(p);
                p.Espera.TrySetResult();
            }
        }
    }
}
