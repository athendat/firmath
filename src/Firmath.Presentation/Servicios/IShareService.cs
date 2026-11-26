// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>Compartir un archivo con otra app (la hoja de Compartir de Android). Windows no lo tiene.</summary>
public interface IShareService
{
    /// <summary>Abre la hoja de Compartir con el PDF de <paramref name="ruta"/> (una ruta o una URI de la plataforma).</summary>
    Task CompartirAsync(string ruta);
}
