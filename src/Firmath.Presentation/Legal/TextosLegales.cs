// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Legal;

/// <summary>
/// La versión de los textos legales que acompaña a esta versión de FIRMATH (Términos y condiciones, Política de
/// privacidad y Descargo de responsabilidad) y dónde se leen. Al cambiar cualquiera de los tres se sube
/// <see cref="Version"/>: la app vuelve a pedir que se acepten.
/// </summary>
public static class TextosLegales
{
    /// <summary>La versión de los tres textos. Es la misma para los tres.</summary>
    public const string Version = "1.0";

    /// <summary>Términos y condiciones.</summary>
    public static Uri Terminos { get; } = new("https://firmath.cu/#terminos");

    /// <summary>Política de privacidad.</summary>
    public static Uri Privacidad { get; } = new("https://firmath.cu/#privacidad");

    /// <summary>Descargo de responsabilidad.</summary>
    public static Uri Descargo { get; } = new("https://firmath.cu/#descargo");

    /// <summary>El código fuente (AGPL-3.0, sección 13: dónde obtenerlo).</summary>
    public static Uri CodigoFuente { get; } = new("https://github.com/athendat/firmath");

    /// <summary>El texto completo de la licencia.</summary>
    public static Uri Licencia { get; } = new("https://github.com/athendat/firmath/blob/main/LICENSE");

    /// <summary>Los componentes de terceros y sus licencias.</summary>
    public static Uri ComponentesDeTerceros { get; } = new("https://github.com/athendat/firmath/blob/main/NOTICE");
}
