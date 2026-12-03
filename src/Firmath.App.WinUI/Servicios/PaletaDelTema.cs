// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// Los colores del tema de FIRMATH en los recursos de la aplicación. Las pantallas usan las mismas claves en los dos
/// temas: solo cambia el diccionario. Como Windows pone ComoWindowsClaro, que apunta a los recursos de Windows y deja el
/// acento del usuario; Papel pone su paleta y redefine el acento con la tinta (AcentoDeTinta.xaml). Ambos son claros: la
/// 1.0 no tiene modo oscuro (ADR 0007). Los cambios se ven cuando el contenido vuelve a resolver sus ThemeResource.
/// </summary>
internal static class PaletaDelTema
{
    // App.xaml arranca con Como Windows: sin el acento de tinta.
    private static bool _conAcentoDeTinta;

    /// <summary>Pone los diccionarios de Como Windows o los de Papel, con su acento.</summary>
    public static void Aplicar(bool comoWindows)
    {
        var recursos = Application.Current.Resources;
        recursos.ThemeDictionaries["Light"] = Cargar(comoWindows ? "ComoWindowsClaro" : "Papel");

        // Sin modo oscuro (ADR 0007): «Dark» lleva el mismo diccionario claro. Un cambio momentáneo a Dark (Refrescar) no
        // puede dejar ver los colores de Como Windows en Papel.
        recursos.ThemeDictionaries["Dark"] = Cargar(comoWindows ? "ComoWindowsClaro" : "Papel");

        var conAcentoDeTinta = !comoWindows;
        if (conAcentoDeTinta == _conAcentoDeTinta)
        {
            return;
        }

        foreach (var (clave, valor) in Cargar("AcentoDeTinta"))
        {
            if (conAcentoDeTinta)
            {
                recursos[clave] = valor;
            }
            else
            {
                recursos.Remove(clave);
            }
        }

        _conAcentoDeTinta = conAcentoDeTinta;
        RenovarFluent();
    }

    /// <summary>
    /// Vuelve a crear los recursos de Fluent para que tomen el acento actual (el de tinta o el de Windows): sus pinceles de
    /// acento leen el color una sola vez, la primera vez que se usan en cada modo.
    /// </summary>
    public static void RenovarFluent()
    {
        var fusionados = Application.Current.Resources.MergedDictionaries;
        for (var i = 0; i < fusionados.Count; i++)
        {
            if (fusionados[i] is XamlControlsResources)
            {
                fusionados[i] = new XamlControlsResources();
                return;
            }
        }
    }

    private static ResourceDictionary Cargar(string nombre) =>
        new() { Source = new Uri($"ms-appx:///Temas/{nombre}.xaml") };
}
