// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Temas;

/// <summary>
/// Los tokens de color y sombra por esquema de Android. Papel y Papel nocturno no se fusionan en los recursos de la
/// app: aquí se crean y se leen por clave, y de ellas salen tanto la extensión <see cref="Token"/> (<c>{t:Token}</c>
/// en XAML) como el método <see cref="Enlazar"/> para el código.
/// </summary>
public static class Tokens
{
    private static readonly Lazy<ResourceDictionary> PaletaClara = new(() => new Papel());
    private static readonly Lazy<ResourceDictionary> PaletaOscura = new(() => new PapelNocturno());

    /// <summary>Devuelve el valor claro (Papel) y el oscuro (Papel nocturno) de una clave.</summary>
    /// <exception cref="KeyNotFoundException">La clave no existe en las dos paletas; el mensaje la nombra.</exception>
    public static (object Claro, object Oscuro) ValoresDe(string clave)
    {
        if (!PaletaClara.Value.TryGetValue(clave, out var claro) || !PaletaOscura.Value.TryGetValue(clave, out var oscuro))
        {
            throw new KeyNotFoundException($"El token «{clave}» no existe en Papel y Papel nocturno.");
        }

        return (claro, oscuro);
    }

    /// <summary>
    /// Equivale a <c>{t:Token clave}</c> para el código: la propiedad sigue el esquema de la app (claro u oscuro) con el
    /// valor de la clave en cada uno.
    /// </summary>
    public static void Enlazar(BindableObject objeto, BindableProperty propiedad, string clave)
    {
        var (claro, oscuro) = ValoresDe(clave);
        objeto.SetAppTheme(propiedad, claro, oscuro);
    }
}
