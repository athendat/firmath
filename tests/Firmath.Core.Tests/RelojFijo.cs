// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;

namespace Firmath.Core.Tests;

/// <summary>El único doble de S1 en este ticket: un reloj que marca la hora que diga la prueba.</summary>
internal sealed class RelojFijo(DateTimeOffset ahora) : IClock
{
    public RelojFijo() : this(DateTimeOffset.UtcNow) { }

    public DateTimeOffset Ahora { get; set; } = ahora;
}
