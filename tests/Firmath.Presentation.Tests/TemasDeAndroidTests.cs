// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Guardas sobre las paletas de Android (Firmath.App.Maui, #56). Las paletas Papel y Papel nocturno no se fusionan en
/// los recursos de la app: las lee la extensión de marcado <c>{t:Token}</c>, así que un token que falta en una de
/// ellas no falla al compilar, sino al cargar la vista. Estas pruebas leen los XAML por ruta porque el proyecto MAUI
/// solo compila para net11.0-android y no se puede referenciar desde estas pruebas.
/// </summary>
public sealed partial class TemasDeAndroidTests
{
    private static readonly XNamespace EspacioXaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    [GeneratedRegex(@"\{t:Token\s+(?<clave>[^}\s]+)\s*\}", RegexOptions.CultureInvariant)]
    private static partial Regex TokenEnXaml();

    [GeneratedRegex(@"Enlazar\([^;]*?""(?<clave>[^""]+)""\s*\);", RegexOptions.CultureInvariant)]
    private static partial Regex TokenEnCodigo();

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

        Assert.NotEmpty(claro);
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

    [Fact]
    public void Cada_token_usado_en_la_app_existe_en_las_dos_paletas()
    {
        // Una clave mal escrita en {t:Token} o en Tokens.Enlazar falla al cargar la vista: se busca aquí, en XAML y en C#.
        var raiz = Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui");
        var claro = Claves("Papel.xaml");
        var oscuro = Claves("PapelNocturno.xaml");
        var usados = new List<string>();
        foreach (var archivo in Directory.EnumerateFiles(raiz, "*", SearchOption.AllDirectories)
                     .Where(f => f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                              && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")))
        {
            var texto = File.ReadAllText(archivo);
            var regex = archivo.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) ? TokenEnXaml() : TokenEnCodigo();
            usados.AddRange(regex.Matches(texto).Select(m => m.Groups["clave"].Value));
        }

        Assert.NotEmpty(usados);
        foreach (var clave in usados.Distinct())
        {
            Assert.True(claro.Contains(clave) && oscuro.Contains(clave), $"El token «{clave}» no está en Papel y Papel nocturno.");
        }
    }

    [Fact]
    public void Los_estilos_que_usa_Ajustes_no_tienen_referencias_dinamicas_de_color()
    {
        // Ajustes usa sus estilos explícitos (tarjeta, campo, enlace, aviso-de-error) y los implícitos de Page, Label y Entry.
        var estilos = XDocument.Load(Path.Combine(CarpetaTemas(), "Estilos.xaml")).Root!;
        var explicitos = new HashSet<string> { "tarjeta", "campo", "enlace", "aviso-de-error" };
        var implicitos = new HashSet<string> { "Page", "Label", "Entry" };

        var conDinamicos = estilos.Elements().Where(e => e.Name.LocalName == "Style")
            .Where(e => explicitos.Contains((string?)e.Attribute(EspacioXaml + "Key") ?? string.Empty)
                     || (e.Attribute(EspacioXaml + "Key") is null && implicitos.Contains((string?)e.Attribute("TargetType") ?? string.Empty)))
            .Where(e => e.Descendants().Any(s => ((string?)s.Attribute("Value") ?? string.Empty).Contains("DynamicResource")))
            .Select(e => (string?)e.Attribute(EspacioXaml + "Key") ?? (string)e.Attribute("TargetType")!)
            .ToList();

        Assert.Empty(conDinamicos);
        Assert.DoesNotContain("DynamicResource", File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui", "Controles", "FranjaDeError.xaml")));
    }
    [Fact]
    public void La_barra_de_secciones_usa_Tokens_Enlazar_y_ninguna_referencia_dinamica()
    {
        // La barra sale también en Ajustes: su fondo, sus iconos y sus textos cambian con el tema forzado (Tokens.Enlazar).
        var codigo = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui", "Vistas", "BarraDeSecciones.cs"));

        Assert.DoesNotContain("DynamicResource", codigo);
        Assert.Contains("Tokens.Enlazar(", codigo);
    }

    [Fact]
    public void Forzar_el_tema_oscuro_es_un_interruptor_de_compilacion_y_sin_el_la_app_es_clara()
    {
        // Solo para probar Ajustes en Papel nocturno: con -p:FirmathTemaOscuro=true se define FORZAR_TEMA_OSCURO. Sin él, la app es clara.
        var raiz = Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui");
        var proyecto = File.ReadAllText(Path.Combine(raiz, "Firmath.App.Maui.csproj"));
        var app = File.ReadAllText(Path.Combine(raiz, "App.xaml.cs"));

        Assert.Contains("FirmathTemaOscuro", proyecto);
        Assert.Contains("FORZAR_TEMA_OSCURO", proyecto);
        Assert.Contains("#if FORZAR_TEMA_OSCURO", app);
        Assert.Contains("UserAppTheme = AppTheme.Dark;", app);
        Assert.Contains("UserAppTheme = AppTheme.Light;", app);
    }
}
