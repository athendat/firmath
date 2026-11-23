// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>Abre una dirección web en el navegador del sistema. Cada plataforma registra el suyo.</summary>
public interface IAbridorDeEnlaces
{
    Task AbrirAsync(Uri direccion);
}
