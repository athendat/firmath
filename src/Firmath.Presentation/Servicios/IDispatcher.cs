namespace Firmath.Presentation.Servicios;

/// <summary>Ejecuta código en el hilo de la interfaz.</summary>
public interface IDispatcher
{
    /// <summary>Si el código actual ya corre en el hilo de la interfaz.</summary>
    bool EnHiloUi { get; }

    /// <summary>Ejecuta <paramref name="accion"/> en el hilo de la interfaz y espera a que termine.</summary>
    Task InvokeAsync(Action accion);
}
