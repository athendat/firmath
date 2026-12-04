// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ajustes;

/// <summary>Atajos sobre <see cref="ISettingsStore"/> para quien solo necesita leer los ajustes.</summary>
public static class ExtensionesDeAlmacenDeAjustes
{
    /// <summary>
    /// Carga los ajustes guardados. Si el archivo no se puede leer (permisos o E/S), devuelve los predeterminados para que la
    /// app siga funcionando; guardar después mostrará el error de permisos. Otros errores se propagan.
    /// </summary>
    /// <param name="almacen">El almacén de ajustes.</param>
    /// <param name="carpetaPorDefecto">La carpeta de firmados de la plataforma, para los predeterminados.</param>
    public static AjustesDeUsuario CargarOPredeterminados(this ISettingsStore almacen, string carpetaPorDefecto)
    {
        ArgumentNullException.ThrowIfNull(almacen);
        try
        {
            return almacen.Cargar(carpetaPorDefecto);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return AjustesDeUsuario.Predeterminados(carpetaPorDefecto);
        }
    }
}
