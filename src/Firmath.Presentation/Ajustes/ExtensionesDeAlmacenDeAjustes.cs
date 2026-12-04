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
        almacen.TryCargarAjustes(carpetaPorDefecto, out var ajustes);
        return ajustes;
    }

    /// <summary>
    /// Como <see cref="CargarOPredeterminados"/>, pero dice si los ajustes se leyeron. Si devuelve <c>false</c>, <paramref name="ajustes"/>
    /// son los predeterminados y el archivo guardado no se ha leído: no debe sobrescribirse.
    /// </summary>
    /// <param name="almacen">El almacén de ajustes.</param>
    /// <param name="carpetaPorDefecto">La carpeta de firmados de la plataforma, para los predeterminados.</param>
    /// <param name="ajustes">Los ajustes leídos, o los predeterminados si la lectura falló.</param>
    /// <returns><c>true</c> si el archivo se leyó; <c>false</c> si falló por permisos o E/S.</returns>
    public static bool TryCargarAjustes(this ISettingsStore almacen, string carpetaPorDefecto, out AjustesDeUsuario ajustes)
    {
        ArgumentNullException.ThrowIfNull(almacen);
        try
        {
            ajustes = almacen.Cargar(carpetaPorDefecto);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ajustes = AjustesDeUsuario.Predeterminados(carpetaPorDefecto);
            return false;
        }
    }
}
