using Firmath.Core;

namespace Firmath.Core.Tests;

/// <summary>El único doble de S1 en este ticket: un reloj que marca la hora que diga la prueba.</summary>
internal sealed class RelojFijo(DateTimeOffset ahora) : IClock
{
    public RelojFijo() : this(DateTimeOffset.UtcNow) { }

    public DateTimeOffset Ahora { get; set; } = ahora;
}
