namespace Firmath.Core;

/// <summary>La hora actual; se simula en las pruebas.</summary>
public interface IClock
{
    DateTimeOffset Ahora { get; }
}
