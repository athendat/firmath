// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;
using System.Text;

namespace Firmath.Presentation.Inicio;

/// <summary>Cómo terminó el splash: sin error, la app pasa a la pantalla inicial; con error, la capa lo muestra.</summary>
public sealed record ResultadoDelSplash(string? Error);

/// <summary>
/// Los tiempos del splash, sin depender de la interfaz (lo que hay que esperar se recibe como función): se ve como mínimo
/// <see cref="Minimo"/>, muestra un indicador de progreso si la inicialización pasa de <see cref="HastaElIndicador"/> y nunca
/// se queda colgado: si la inicialización falla o pasa de <see cref="Limite"/>, devuelve el error para mostrarlo en la capa.
/// </summary>
public sealed class SplashDeArranque(Func<TimeSpan, Task> esperar)
{
    private static readonly CompositeFormat NoPudoIniciarse = CompositeFormat.Parse(Textos.Splash_NoPudoIniciarse);

    /// <summary>Lo que anuncia el lector de pantalla mientras se ve el splash.</summary>
    public static string TextoIniciando => Textos.Splash_Iniciando;

    /// <summary>El botón del error, que cierra la app.</summary>
    public static string TextoCerrar => Textos.Splash_Cerrar;

    /// <summary>El nombre accesible de la imagen del crédito.</summary>
    public static string TextoDesarrolladoPor => Textos.Splash_DesarrolladoPor;

    /// <summary>Lo mínimo que se ve el splash, para que no parpadee.</summary>
    public static readonly TimeSpan Minimo = TimeSpan.FromSeconds(2);

    /// <summary>Si la inicialización tarda más que esto, aparece un indicador de progreso pequeño.</summary>
    public static readonly TimeSpan HastaElIndicador = TimeSpan.FromSeconds(3);

    /// <summary>Si la inicialización tarda más que esto, se da por colgada y se muestra el error.</summary>
    public static readonly TimeSpan Limite = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Ejecuta la inicialización y espera, como mínimo, <see cref="Minimo"/>. Si la inicialización pasa de
    /// <see cref="HastaElIndicador"/>, llama una vez a <paramref name="mostrarIndicador"/>. Un error no espera al mínimo.
    /// </summary>
    public async Task<ResultadoDelSplash> EjecutarAsync(Func<Task> inicializar, Action mostrarIndicador)
    {
        var minimo = esperar(Minimo);
        var indicador = esperar(HastaElIndicador);
        var limite = esperar(Limite);

        Task trabajo;
        try
        {
            trabajo = inicializar();
        }
#pragma warning disable CA1031 // Cualquier fallo de arranque se muestra en el splash: no puede quedarse detrás de él.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            return Fallo(ex);
        }

        if (await Task.WhenAny(trabajo, indicador).ConfigureAwait(true) != trabajo)
        {
            mostrarIndicador();
        }

        if (await Task.WhenAny(trabajo, limite).ConfigureAwait(true) != trabajo)
        {
            // Si al final termina con error, que no quede como excepción sin observar.
            _ = trabajo.ContinueWith(t => _ = t.Exception, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
            return new ResultadoDelSplash(Textos.Splash_TardaDemasiado);
        }

        try
        {
            await trabajo.ConfigureAwait(true);
        }
#pragma warning disable CA1031 // Ídem: el fallo se lee en la capa, nunca en una ventana emergente.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            return Fallo(ex);
        }

        await minimo.ConfigureAwait(true);
        return new ResultadoDelSplash(null);
    }

    /// <summary>El texto del error de arranque para <paramref name="ex"/>: "FIRMATH no pudo iniciarse. …".</summary>
    public static string ErrorAlIniciar(Exception ex)
    {
        ArgumentNullException.ThrowIfNull(ex);
        return string.Format(CultureInfo.CurrentCulture, NoPudoIniciarse, ex.Message);
    }

    private static ResultadoDelSplash Fallo(Exception ex) => new(ErrorAlIniciar(ex));
}
