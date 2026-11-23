// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>La versión del producto que muestra el pie de Ajustes. Cada app la toma de su propio origen (el paquete en Windows).</summary>
public interface IVersionDelProducto
{
    /// <summary>La versión en SemVer (X.Y.Z), sin revisión ni sufijos de compilación.</summary>
    string Version { get; }
}
