// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Navegacion;

/// <summary>
/// Lo que la plataforma tiene que hacer con sus páginas tras una navegación.
/// </summary>
/// <param name="Retiradas">
/// Cuántas pantallas de la cima de la pila anterior se retiran, contando la que estaba visible.
/// </param>
/// <param name="Nueva">
/// Si hay que abrir una página nueva para <paramref name="ViewModelVisible"/>; si es
/// <see langword="false"/>, se vuelve a la página que ya existía para él.
/// </param>
/// <param name="ViewModelVisible">El ViewModel que queda a la vista.</param>
public sealed record CambioDeNavegacion(int Retiradas, bool Nueva, object ViewModelVisible);
