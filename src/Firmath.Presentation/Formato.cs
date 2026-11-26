// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;

namespace Firmath.Presentation;

/// <summary>Rellena los textos con huecos de Textos.resx.</summary>
internal static class Formato
{
    /// <summary>Aplica <paramref name="argumentos"/> a <paramref name="plantilla"/> con la cultura invariante.</summary>
    public static string Aplicar(string plantilla, params object[] argumentos)
    {
        // Pocas llamadas por pantalla: cachear un CompositeFormat por texto no compensa.
#pragma warning disable CA1863
        return string.Format(CultureInfo.InvariantCulture, plantilla, argumentos);
#pragma warning restore CA1863
    }
}
