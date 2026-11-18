using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>
/// <see cref="INavigationService"/> simulado para las pruebas S3: usa las reglas de la pila
/// de Presentation y, en lugar de mostrar páginas, recuerda qué ViewModel quedó a la vista.
/// </summary>
internal sealed class NavegacionSimulada : NavegacionBase
{
    public NavegacionSimulada()
        : base(CrearViewModel)
    {
    }

    /// <summary>El ViewModel que la app estaría mostrando.</summary>
    public object? Visible { get; private set; }

    /// <summary>Cuántas pantallas retiró la plataforma en total.</summary>
    public int PantallasRetiradas { get; private set; }

    protected override Task MostrarAsync(CambioDeNavegacion cambio)
    {
        PantallasRetiradas += cambio.Retiradas;
        Visible = cambio.ViewModelVisible;
        return Task.CompletedTask;
    }

    private static object CrearViewModel(Type tipo) =>
        tipo == typeof(MesaViewModel) ? new MesaViewModel() : Activator.CreateInstance(tipo)!;
}
