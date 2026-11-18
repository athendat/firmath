namespace Firmath.Presentation.Navegacion;

/// <summary>Un ViewModel que recibe el parámetro con el que se navegó a su pantalla.</summary>
public interface INavegable
{
    /// <summary>Se llama al abrir la pantalla, antes de mostrarla.</summary>
    Task AlLlegarAsync(object? parametro);
}

/// <summary>
/// Un ViewModel que cierra un flujo: al navegar a él, la pila se vacía hasta la Mesa y
/// "volver" lleva a la Mesa (por ejemplo, Firmado).
/// </summary>
#pragma warning disable CA1040 // Interfaz de marca: la regla de la pila depende solo del tipo.
public interface IVaciaLaPila;
#pragma warning restore CA1040
