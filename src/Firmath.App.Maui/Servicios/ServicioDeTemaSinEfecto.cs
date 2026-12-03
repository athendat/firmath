// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Servicios;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// El tema de Android: en esta etapa la app siempre es Papel y Ajustes no tiene sección Tema (#53). Por eso este servicio
/// no hace nada; existe para que Presentation tenga su servicio de tema registrado.
/// </summary>
internal sealed class ServicioDeTemaSinEfecto : IServicioDeTema
{
    /// <inheritdoc />
    public void Aplicar(Tema tema)
    {
    }
}
