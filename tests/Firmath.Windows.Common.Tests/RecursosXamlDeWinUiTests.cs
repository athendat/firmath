// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Firmath.Windows.Common.Tests;

/// <summary>
/// Guardas sobre los diccionarios de recursos de la app WinUI: un recurso que falta en un tema o de
/// tipo equivocado no falla al compilar, sino al cargar la página o al cambiar de tema.
/// </summary>
public sealed partial class RecursosXamlDeWinUiTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string CarpetaWinUi()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "src", "Firmath.App.WinUI")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "src", "Firmath.App.WinUI");
    }

    private static Dictionary<string, string> Claves(string archivo) =>
        XDocument.Load(Path.Combine(CarpetaWinUi(), archivo)).Root!.Elements()
            .Where(e => e.Attribute(X + "Key") is not null)
            .ToDictionary(e => (string)e.Attribute(X + "Key")!, e => e.Name.LocalName);

    [Fact]
    public void El_tema_claro_y_el_oscuro_definen_las_mismas_claves_con_los_mismos_tipos()
    {
        var claro = Claves("Temas/Papel.xaml");
        var oscuro = Claves("Temas/PapelNocturno.xaml");

        Assert.Empty(claro.Keys.Except(oscuro.Keys));
        Assert.Empty(oscuro.Keys.Except(claro.Keys));
        Assert.All(claro, par => Assert.Equal(par.Value, oscuro[par.Key]));
    }

    [Theory]
    [InlineData("Temas/ComoWindowsClaro.xaml")]
    [InlineData("Temas/ComoWindowsOscuro.xaml")]
    public void Como_Windows_define_las_mismas_claves_propias_con_los_mismos_tipos_que_Papel_y_Papel_nocturno(string archivo)
    {
        var papel = TiposPropios("Temas/Papel.xaml");
        var comoWindows = TiposPropios(archivo);

        Assert.Empty(papel.Keys.Except(comoWindows.Keys));
        Assert.Empty(comoWindows.Keys.Except(papel.Keys));
        Assert.All(papel, par => Assert.Equal(par.Value, comoWindows[par.Key]));
    }

    [Theory]
    [InlineData("Temas/ComoWindowsClaro.xaml")]
    [InlineData("Temas/ComoWindowsOscuro.xaml")]
    public void Como_Windows_no_redefine_ningun_recurso_de_Windows(string archivo)
    {
        // Sin claves de Fluent (PascalCase): los colores, el acento y los materiales son los de Windows.
        var deFluent = Claves(archivo).Keys.Where(clave => !EsPropia(clave));

        Assert.Empty(deFluent);
    }

    [Fact]
    public void El_acento_de_tinta_solo_se_redefine_en_Papel_y_Papel_nocturno()
    {
        // En App.xaml mandaría también en Como Windows; el acento de tinta va en su propio diccionario, que solo se
        // fusiona con Papel y Papel nocturno.
        var app = XDocument.Load(Path.Combine(CarpetaWinUi(), "App.xaml")).Descendants()
            .Select(e => (string?)e.Attribute(X + "Key"))
            .OfType<string>();
        var acentoDeTinta = Claves("Temas/AcentoDeTinta.xaml");

        Assert.DoesNotContain(app, clave => clave.StartsWith("SystemAccentColor", StringComparison.Ordinal));
        Assert.Contains("SystemAccentColor", acentoDeTinta.Keys);
        Assert.All(acentoDeTinta.Keys, clave => Assert.StartsWith("SystemAccentColor", clave, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Temas/Papel.xaml", "#1E2C6E")]
    [InlineData("Temas/PapelNocturno.xaml", "#9FB0F0")]
    [InlineData("Temas/ComoWindowsClaro.xaml", "#1E2C6E")]
    [InlineData("Temas/ComoWindowsOscuro.xaml", "#9FB0F0")]
    public void La_tinta_de_marca_es_el_azul_de_FIRMATH_y_no_depende_del_acento(string archivo, string azul)
    {
        var raiz = XDocument.Load(Path.Combine(CarpetaWinUi(), archivo)).Root!;
        var color = raiz.Elements().Single(e => (string?)e.Attribute(X + "Key") == "tinta-marca-color");
        var pincel = raiz.Elements().Single(e => (string?)e.Attribute(X + "Key") == "tinta-marca");

        Assert.Equal("Color", color.Name.LocalName);
        Assert.Equal(azul, color.Value.Trim(), ignoreCase: true);
        Assert.Equal("SolidColorBrush", pincel.Name.LocalName);
        Assert.Equal("{StaticResource tinta-marca-color}", (string?)pincel.Attribute("Color"));
    }

    [Fact]
    public void La_app_fija_el_tema_claro_para_que_Fluent_y_los_controles_del_sistema_no_pasen_a_oscuro()
    {
        // Sin modo oscuro en la 1.0 (ADR 0007): Como Windows se ve siempre en Fluent claro, aunque Windows esté en oscuro.
        var app = XDocument.Load(Path.Combine(CarpetaWinUi(), "App.xaml")).Root!;

        Assert.Equal("Light", (string?)app.Attribute("RequestedTheme"));
    }

    [Fact]
    public void El_diccionario_Dark_de_la_app_apunta_al_claro_y_no_hay_ningun_tema_oscuro()
    {
        // Refrescar pasa un instante por Dark para volver a resolver los recursos: ese instante tiene que ver el papel claro.
        var app = XDocument.Load(Path.Combine(CarpetaWinUi(), "App.xaml")).Descendants()
            .Single(e => (string?)e.Attribute(X + "Key") == "Dark");

        Assert.Equal("ms-appx:///Temas/ComoWindowsClaro.xaml", (string?)app.Attribute("Source"));
    }

    [Fact]
    public void Cada_recurso_propio_que_usa_el_XAML_existe_en_los_diccionarios()
    {
        // Lo que no depende del tema puede estar en cualquier XAML de la app (Tokens.xaml, App.xaml y los recursos locales
        // de las páginas). Lo que depende del tema tiene que estar en los cuatro diccionarios de tema.
        var temas = DiccionariosDeTema.Select(d => Claves(d).Keys.ToHashSet()).ToList();
        var definidos = ArchivosXaml()
            .Where(f => !DiccionariosDeTema.Any(d => f.EndsWith(d.Replace('/', Path.DirectorySeparatorChar), StringComparison.Ordinal)))
            .SelectMany(f => XDocument.Load(f).Descendants())
            .Select(e => (string?)e.Attribute(X + "Key"))
            .OfType<string>()
            .ToHashSet();

        var faltan = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            var propias = archivo.Contains($"{Path.DirectorySeparatorChar}Temas{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                ? Claves(Path.GetRelativePath(CarpetaWinUi(), archivo)).Keys.ToHashSet()
                : [];
            foreach (Match m in ReferenciaRegex().Matches(File.ReadAllText(archivo)))
            {
                var clave = m.Groups["clave"].Value;

                // Las claves en minúscula son de FIRMATH; las de Fluent (PascalCase) las pone el SDK.
                if (EsPropia(clave) && !definidos.Contains(clave) && !propias.Contains(clave) && !temas.All(t => t.Contains(clave)))
                {
                    faltan.Add($"{Path.GetFileName(archivo)}: {clave}");
                }
            }
        }

        Assert.Empty(faltan);
    }

    [Fact]
    public void La_Mesa_define_las_medidas_de_la_fila_y_de_la_zona_como_recursos_Double()
    {
        var recursos = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "MesaPage.xaml")).Descendants()
            .Where(e => e.Attribute(X + "Key") is not null)
            .ToDictionary(e => (string)e.Attribute(X + "Key")!, e => (e.Name.LocalName, e.Value.Trim()));

        Assert.Equal(("Double", "56"), recursos["alto-fila-reciente"]);
        Assert.Equal(("Double", "280"), recursos["alto-zona-con-recientes"]);
        Assert.Equal(("Double", "420"), recursos["alto-zona-sin-recientes"]);
    }

    private static readonly string[] DiccionariosDeTema =
        ["Temas/Papel.xaml", "Temas/PapelNocturno.xaml", "Temas/ComoWindowsClaro.xaml", "Temas/ComoWindowsOscuro.xaml"];

    private static bool EsPropia(string clave) => char.IsLower(clave[0]);

    /// <summary>
    /// Las claves propias de un diccionario de tema con el tipo del recurso al que llevan: un StaticResource toma el tipo del
    /// recurso al que apunta y, si es de Windows, el que dice su nombre en Fluent (los pinceles acaban en "Brush").
    /// </summary>
    private static Dictionary<string, string> TiposPropios(string archivo)
    {
        var claves = Claves(archivo);
        var elementos = XDocument.Load(Path.Combine(CarpetaWinUi(), archivo)).Root!.Elements()
            .Where(e => e.Attribute(X + "Key") is not null)
            .ToDictionary(e => (string)e.Attribute(X + "Key")!);

        string Tipo(string clave)
        {
            if (!claves.TryGetValue(clave, out var tipo))
            {
                return clave.EndsWith("Brush", StringComparison.Ordinal) ? "SolidColorBrush" : "Color";
            }

            return tipo == "StaticResource" ? Tipo((string)elementos[clave].Attribute("ResourceKey")!) : tipo;
        }

        return claves.Keys.Where(EsPropia).ToDictionary(clave => clave, Tipo);
    }

    [Fact]
    public void Padding_Margin_y_BorderThickness_solo_usan_recursos_Thickness()
    {
        var tokens = Claves("Temas/Tokens.xaml");
        var mal = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            foreach (Match m in ThicknessRegex().Matches(File.ReadAllText(archivo)))
            {
                var clave = m.Groups["clave"].Value;
                if (tokens.TryGetValue(clave, out var tipo) && tipo != "Thickness")
                {
                    mal.Add($"{Path.GetFileName(archivo)}: {m.Groups["atributo"].Value}={clave} es {tipo}");
                }
            }
        }

        Assert.Empty(mal);
    }

    private static IEnumerable<string> ArchivosXaml() =>
        Directory.EnumerateFiles(CarpetaWinUi(), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    [GeneratedRegex(@"\{(?:ThemeResource|StaticResource)\s+(?<clave>[^\s}]+)\s*\}")]
    private static partial Regex ReferenciaRegex();

    [GeneratedRegex(@"(?<atributo>Padding|Margin|BorderThickness)=""\{(?:ThemeResource|StaticResource)\s+(?<clave>[^\s}]+)\s*\}""")]
    private static partial Regex ThicknessRegex();
}
