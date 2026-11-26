// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core;

/// <summary>La hora actual; se simula en las pruebas.</summary>
public interface IClock
{
    DateTimeOffset Ahora { get; }
}
