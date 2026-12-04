// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Almacén de ajustes sin disco. Es el que usa la app por defecto hasta que la plataforma registre el suyo;
/// los ajustes no sobreviven al cierre de la app.
/// </summary>
public class AlmacenDeAjustesEnMemoria : ISettingsStore
{
    private AjustesDeUsuario? _guardados;

    /// <inheritdoc />
    public virtual AjustesDeUsuario Cargar(string carpetaPorDefecto) =>
        _guardados ?? AjustesDeUsuario.Predeterminados(carpetaPorDefecto);

    /// <inheritdoc />
    public virtual void Guardar(AjustesDeUsuario ajustes)
    {
        ArgumentNullException.ThrowIfNull(ajustes);
        _guardados = ajustes;
    }
}
