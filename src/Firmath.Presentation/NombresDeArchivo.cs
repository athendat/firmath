// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation;

/// <summary>
/// Caracteres que no valen en un nombre de archivo. Es la misma lista en todas las plataformas (la de Windows):
/// <see cref="Path.GetInvalidFileNameChars"/> en Linux y Android solo excluye "/" y el nulo, y un PDF firmado en
/// el móvil acaba abriéndose en Windows.
/// </summary>
internal static class NombresDeArchivo
{
    public static readonly char[] Invalidos = [.. Enumerable.Range(0, 32).Select(i => (char)i), '"', '*', '/', ':', '<', '>', '?', '\\', '|'];
}
