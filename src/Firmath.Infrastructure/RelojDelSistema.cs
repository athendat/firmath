using Firmath.Core;

namespace Firmath.Infrastructure;

/// <summary>La hora del equipo.</summary>
public sealed class RelojDelSistema : IClock
{
    public DateTimeOffset Ahora => DateTimeOffset.UtcNow;
}
