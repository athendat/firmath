// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;

namespace Firmath.Infrastructure;

/// <summary>La hora del equipo.</summary>
public sealed class RelojDelSistema : IClock
{
    public DateTimeOffset Ahora => DateTimeOffset.UtcNow;
}
