// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;

namespace Firmath.Presentation.Servicios;

/// <summary>
/// Aplica un tema a la ventana de la app. Cada plataforma lo implementa asignando su interruptor de tema; no guarda estado
/// ni conoce colores (los colores los decide cada plataforma con sus propios recursos).
/// </summary>
public interface IServicioDeTema
{
    /// <summary>Aplica <paramref name="tema"/> a toda la ventana, al momento.</summary>
    void Aplicar(Tema tema);
}
