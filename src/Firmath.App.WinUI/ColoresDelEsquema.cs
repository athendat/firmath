// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

using Windows.UI;

namespace Firmath.App.WinUI;

/// <summary>
/// Lee un color del esquema que la ventana muestra ahora (Papel o Papel nocturno), del diccionario de tema de la app. Solo lee:
/// nunca modifica los diccionarios. Si el recurso no está, devuelve el respaldo.
/// </summary>
internal static class ColoresDelEsquema
{
    /// <summary>Si el elemento muestra el esquema oscuro en este momento.</summary>
    public static bool EsOscuro(FrameworkElement elemento) => elemento.ActualTheme == ElementTheme.Dark;

    /// <summary>El color <paramref name="recurso"/> del esquema oscuro o claro, sea un <c>Color</c> o un pincel sólido.</summary>
    public static Color Leer(bool oscuro, string recurso, Color respaldo)
    {
        var clave = oscuro ? "Dark" : "Light";
        if (Application.Current.Resources.ThemeDictionaries.TryGetValue(clave, out var tema)
            && tema is ResourceDictionary diccionario
            && diccionario.TryGetValue(recurso, out var valor))
        {
            return valor switch
            {
                Color color => color,
                SolidColorBrush pincel => pincel.Color,
                _ => respaldo,
            };
        }

        return respaldo;
    }
}
