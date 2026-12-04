// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Xml.Linq;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Guardas sobre las paletas de Android (Firmath.App.Maui, #56). Las paletas Papel y Papel nocturno no se fusionan en
/// los recursos de la app: las lee la extensión de marcado <c>{t:Token}</c>, así que un token que falta en una de
/// ellas no falla al compilar, sino al cargar la vista. Estas pruebas leen los XAML por ruta porque el proyecto MAUI
/// solo compila para net11.0-android y no se puede referenciar desde estas pruebas.
/// </summary>
public sealed class TemasDeAndroidTests
{
    private static readonly XNamespace EspacioXaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Firmath.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró Firmath.slnx.");
    }

    private static string CarpetaTemas() => Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui", "Temas");

    private static HashSet<string> Claves(string archivo) =>
        XDocument.Load(Path.Combine(CarpetaTemas(), archivo)).Root!.Elements()
            .Where(e => e.Attribute(EspacioXaml + "Key") is not null)
            .Select(e => (string)e.Attribute(EspacioXaml + "Key")!)
            .ToHashSet();

    [Fact]
    public void Papel_y_Papel_nocturno_de_Android_tienen_exactamente_las_mismas_claves()
    {
        // Un token que falta en una de las dos paletas no se ve hasta cambiar de tema: se comprueba aquí, no en el teléfono.
        var claro = Claves("Papel.xaml");
        var oscuro = Claves("PapelNocturno.xaml");

        Assert.Empty(claro.Except(oscuro));
        Assert.Empty(oscuro.Except(claro));
    }

    [Fact]
    public void La_pantalla_Ajustes_usa_la_extension_de_marcado_y_ninguna_referencia_dinamica()
    {
        // Ajustes es la prueba de la extensión: sus colores van con {t:Token} y no quedan DynamicResource.
        var xaml = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui", "Vistas", "AjustesPage.xaml"));

        Assert.DoesNotContain("DynamicResource", xaml);
        Assert.Contains("{t:Token ", xaml);
    }
}
