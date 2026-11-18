namespace Firmath.Presentation.Navegacion;

/// <summary>
/// Navegación por ViewModel. La pila tiene una sola rama y su raíz es siempre la Mesa:
/// Mesa → Colocar → Confirmar → Firmado, y Verificar, Mis certificados y Ajustes se abren
/// desde la Mesa y vuelven a ella.
/// </summary>
public interface INavigationService
{
    /// <summary>Los ViewModels de la pila, de la Mesa (primero) a la pantalla visible (último).</summary>
    IReadOnlyList<Type> Pila { get; }

    /// <summary>Si hay alguna pantalla por debajo de la visible.</summary>
    bool PuedeVolver { get; }

    /// <summary>Muestra la Mesa como raíz de la pila. Las apps lo llaman una vez al arrancar.</summary>
    Task IniciarAsync();

    /// <summary>
    /// Abre la pantalla de <typeparamref name="TViewModel"/> encima de la visible y le entrega
    /// <paramref name="parametro"/> si implementa <see cref="INavegable"/>. Si la pantalla ya
    /// estaba en la pila, se retiran ella y las que tenía encima antes de abrirla de nuevo; si
    /// implementa <see cref="IVaciaLaPila"/>, la pila se vacía hasta la Mesa antes de abrirla.
    /// </summary>
    Task NavigateTo<TViewModel>(object? parametro = null)
        where TViewModel : class;

    /// <summary>Retira la pantalla visible. En la Mesa no hace nada.</summary>
    Task VolverAsync();

    /// <summary>Vacía la pila hasta la Mesa.</summary>
    Task VolverALaMesaAsync();
}
