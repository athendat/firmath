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

    [Fact]
    public void Cada_recurso_propio_que_usa_el_XAML_existe_en_los_diccionarios()
    {
        // Claves definidas en cualquier XAML de la app (los diccionarios y los recursos locales de las páginas).
        var definidos = ArchivosXaml()
            .SelectMany(f => XDocument.Load(f).Descendants())
            .Select(e => (string?)e.Attribute(X + "Key"))
            .OfType<string>()
            .ToHashSet();

        var faltan = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            foreach (Match m in ReferenciaRegex().Matches(File.ReadAllText(archivo)))
            {
                var clave = m.Groups["clave"].Value;

                // Las claves en minúscula son de FIRMATH; las de Fluent (PascalCase) las pone el SDK.
                if (char.IsLower(clave[0]) && !definidos.Contains(clave))
                {
                    faltan.Add($"{Path.GetFileName(archivo)}: {clave}");
                }
            }
        }

        Assert.Empty(faltan);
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
