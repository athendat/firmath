// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Almacén de los ajustes del usuario, implementado por cada app (en Windows, un JSON en LocalState).
/// </summary>
public interface ISettingsStore
{
    /// <summary>Los ajustes guardados o, si no hay ninguno, los predeterminados con <paramref name="carpetaPorDefecto"/>.</summary>
    AjustesDeUsuario Cargar(string carpetaPorDefecto);

    /// <summary>Guarda los ajustes. Lanza <see cref="IOException"/> o <see cref="UnauthorizedAccessException"/> si no puede escribir.</summary>
    void Guardar(AjustesDeUsuario ajustes);
}
