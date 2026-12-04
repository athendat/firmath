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

    // Llamadas que reciben claves de token en C#: Tokens.Enlazar(...), Tokens.ColorClaro(...) y el Trazo de la barra, que pasa la clave por otro método.
    [GeneratedRegex(@"\b(?:Enlazar|ColorClaro|Trazo)\((?<argumentos>[^;\r\n]*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex LlamadaConToken();

    // Lecturas de color de los recursos de la app: TryGetValue, ContainsKey, el indexador Resources["…"], MergedDictionaries o el Papel fusionado.
    [GeneratedRegex(@"Resources\??\.\s*(?:TryGetValue|ContainsKey|MergedDictionaries)|Resources\??\[|OfType<Papel>", RegexOptions.CultureInvariant)]
    private static partial Regex LecturaDeRecursos();

    [GeneratedRegex(@"""(?<clave>[^""]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex LiteralDeCadena();

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Firmath.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró Firmath.slnx.");
    }

    private static string CarpetaMaui() => Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui");

    private static string CarpetaTemas() => Path.Combine(CarpetaMaui(), "Temas");

    // Los .xaml y .cs de la app, sin obj ni bin.
    private static IEnumerable<string> ArchivosDeCodigo() =>
        Directory.EnumerateFiles(CarpetaMaui(), "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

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
        var xaml = File.ReadAllText(Path.Combine(CarpetaMaui(), "Vistas", "AjustesPage.xaml"));

        Assert.DoesNotContain("DynamicResource", xaml);
        Assert.Contains("{t:Token ", xaml);
    }

    [Fact]
    public void Cada_token_usado_en_la_app_existe_en_las_dos_paletas()
    {
        // Una clave mal escrita en {t:Token}, en Tokens.Enlazar o en un Trazo de la barra falla al cargar la vista: se busca aquí.
        var claro = Claves("Papel.xaml");
        var oscuro = Claves("PapelNocturno.xaml");
        var usados = new List<string>();
        foreach (var archivo in ArchivosDeCodigo())
        {
            var texto = File.ReadAllText(archivo);
            if (archivo.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                usados.AddRange(TokenEnXaml().Matches(texto).Select(m => m.Groups["clave"].Value));
                continue;
            }

            foreach (Match llamada in LlamadaConToken().Matches(texto))
            {
                usados.AddRange(LiteralDeCadena().Matches(llamada.Groups["argumentos"].Value).Select(m => m.Groups["clave"].Value));
            }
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
        // Ajustes usa sus estilos explícitos (tarjeta, campo, enlace, aviso-de-error, secundario) y los implícitos de Page, Label y Entry.
        var estilos = XDocument.Load(Path.Combine(CarpetaTemas(), "Estilos.xaml")).Root!;
        var explicitos = new HashSet<string> { "tarjeta", "campo", "enlace", "aviso-de-error", "secundario" };
        var implicitos = new HashSet<string> { "Page", "Label", "Entry" };

        var conDinamicos = estilos.Elements().Where(e => e.Name.LocalName == "Style")
            .Where(e => explicitos.Contains((string?)e.Attribute(EspacioXaml + "Key") ?? string.Empty)
                     || (e.Attribute(EspacioXaml + "Key") is null && implicitos.Contains((string?)e.Attribute("TargetType") ?? string.Empty)))
            .Where(e => e.Descendants().Any(s => ((string?)s.Attribute("Value") ?? string.Empty).Contains("DynamicResource")))
            .Select(e => (string?)e.Attribute(EspacioXaml + "Key") ?? (string)e.Attribute("TargetType")!)
            .ToList();

        Assert.Empty(conDinamicos);
        Assert.DoesNotContain("DynamicResource", File.ReadAllText(Path.Combine(CarpetaMaui(), "Controles", "FranjaDeError.xaml")));
    }

    [Theory]
    [InlineData("Vistas", "BarraDeSecciones.cs")]
    [InlineData("Controles", "FranjaDeError.xaml.cs")]
    public void El_codigo_de_la_barra_y_la_franja_usa_Tokens_Enlazar_y_ninguna_referencia_dinamica(string carpeta, string archivo)
    {
        // Las dos salen en Ajustes: su color lo fija el código, así que tiene que cambiar con el tema forzado (Tokens.Enlazar).
        var codigo = File.ReadAllText(Path.Combine(CarpetaMaui(), carpeta, archivo));

        Assert.DoesNotContain("DynamicResource", codigo);
        Assert.Contains("Tokens.Enlazar(", codigo);
    }

    [Fact]
    public void Ninguna_vista_ni_codigo_de_Android_usa_referencias_dinamicas()
    {
        // Con Papel fuera de los recursos de la app, una DynamicResource no encontraría su color: todas pasan a {t:Token} o a Tokens.Enlazar.
        var ofensores = ArchivosDeCodigo()
            .Where(f => File.ReadAllText(f).Contains("DynamicResource", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(CarpetaMaui(), f))
            .ToList();

        Assert.True(ofensores.Count == 0, $"Quedan referencias dinámicas en: {string.Join(", ", ofensores)}");
    }

    [Fact]
    public void Ningun_codigo_de_Android_lee_colores_de_los_recursos_de_la_app()
    {
        // Papel sale de los recursos: lo que pintan las barras, la hoja y el lienzo lo lee de la paleta con Tokens.ColorClaro.
        var ofensores = ArchivosDeCodigo()
            .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Where(f => LecturaDeRecursos().IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(CarpetaMaui(), f))
            .ToList();

        Assert.True(ofensores.Count == 0, $"Leen colores de los recursos de la app: {string.Join(", ", ofensores)}");
    }

    [Theory]
    [InlineData("Servicios", "HojaDeColocar.cs")]
    [InlineData("Servicios", "LienzoDeFirma.cs")]
    public void Los_colores_del_papel_y_la_tinta_que_pinta_el_codigo_salen_de_Tokens_ColorClaro(string carpeta, string archivo)
    {
        // La hoja, el lienzo y las barras pintan siempre con Papel (claro), no con el tema: por eso leen el valor claro de la paleta.
        var codigo = File.ReadAllText(Path.Combine(CarpetaMaui(), carpeta, archivo));

        Assert.Contains("Tokens.ColorClaro(", codigo);
    }

    [Fact]
    public void Las_barras_del_sistema_siguen_el_esquema_actual_y_se_repintan_al_cambiar_de_tema()
    {
        // Es la única pieza que reacciona por código al cambio de tema: Papel o Papel nocturno según RequestedTheme, con los
        // iconos claros u oscuros, y se suscribe a RequestedThemeChanged desde App (SeguirElTema).
        var barras = File.ReadAllText(Path.Combine(CarpetaMaui(), "Servicios", "BarrasDelSistema.cs"));
        var app = File.ReadAllText(Path.Combine(CarpetaMaui(), "App.xaml.cs"));

        Assert.Contains("Tokens.ValoresDe(\"papel\")", barras);
        Assert.Contains("Application.Current?.RequestedTheme", barras);
        Assert.Contains("AppearanceLightStatusBars = !oscuro", barras);
        Assert.Contains("AppearanceLightNavigationBars = !oscuro", barras);
        Assert.Contains("RequestedThemeChanged += ", barras);
        Assert.Contains("BarrasDelSistema.SeguirElTema(this)", app);
    }

    [Fact]
    public void La_pantalla_de_inicio_tiene_recursos_de_noche_con_los_valores_de_Papel_nocturno()
    {
        // La pantalla de inicio sigue al modo del teléfono (no al tema elegido): con el teléfono en modo noche, sale oscura.
        // Sus valores son los de Papel nocturno; la prueba los compara con la paleta para que no se separen.
        var noche = Path.Combine(CarpetaMaui(), "Platforms", "Android", "Resources", "values-night");
        var colores = XDocument.Load(Path.Combine(noche, "colors.xml")).Root!.Elements("color")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Value.Trim(), StringComparer.Ordinal);
        var paletaNocturna = XDocument.Load(Path.Combine(CarpetaTemas(), "PapelNocturno.xaml")).Root!;
        string Nocturno(string clave) => paletaNocturna.Elements().Single(e => (string?)e.Attribute("{http://schemas.microsoft.com/winfx/2009/xaml}Key") == clave).Value.Trim();

        Assert.Equal(Nocturno("papel"), colores["maui_splash_color"], ignoreCase: true);
        Assert.Equal(Nocturno("grafito-suave"), colores["firmath_credito"], ignoreCase: true);

        var barra = XDocument.Load(Path.Combine(noche, "bools.xml")).Root!.Elements("bool")
            .Single(e => (string?)e.Attribute("name") == "firmath_barra_clara");
        Assert.Equal("false", barra.Value.Trim());
    }

    [Fact]
    public void Tokens_declara_ColorClaro_que_devuelve_el_color_claro_de_una_clave()
    {
        var tokens = File.ReadAllText(Path.Combine(CarpetaTemas(), "Tokens.cs"));

        Assert.Matches(@"public static Color ColorClaro\(string clave\)", tokens);
    }

    [Fact]
    public void App_xaml_no_fusiona_Papel_en_los_recursos_de_la_app()
    {
        // Papel lo leen Tokens y {t:Token}; fusionado en la app, volvería a ser un diccionario de recursos del que dependen las vistas.
        // Se comprueba la lista de fusionados entera (cualquier prefijo, cualquier origen): solo puede quedar Estilos.xaml.
        var app = XDocument.Load(Path.Combine(CarpetaMaui(), "App.xaml")).Root!;
        var fusionados = app.Descendants()
            .Where(e => e.Name.LocalName.EndsWith(".MergedDictionaries", StringComparison.Ordinal))
            .SelectMany(e => e.Elements())
            .Select(e => (e.Name.LocalName, Source: (string?)e.Attribute("Source")))
            .ToList();

        Assert.Equal(new[] { ("ResourceDictionary", (string?)"Temas/Estilos.xaml") }, fusionados);
        Assert.DoesNotContain(app.Descendants(), e => e.Name.LocalName == "Papel");
    }

    [Fact]
    public void ServicioDeTemaEnLaApp_asigna_el_interruptor_de_la_app_con_los_tres_temas()
    {
        // El tema de Android es el UserAppTheme de la aplicación: Claro → Light, Oscuro → Dark, Sistema → Unspecified (sigue al teléfono).
        var servicio = File.ReadAllText(Path.Combine(CarpetaMaui(), "Servicios", "ServicioDeTemaEnLaApp.cs"));

        Assert.Contains(": IServicioDeTema", servicio);
        Assert.Matches(@"Tema\.Claro\s*=>\s*AppTheme\.Light", servicio);
        Assert.Matches(@"Tema\.Oscuro\s*=>\s*AppTheme\.Dark", servicio);
        Assert.Matches(@"Tema\.Sistema\s*=>\s*AppTheme\.Unspecified", servicio);
        Assert.Contains("Application.Current", servicio);
        Assert.Contains("UserAppTheme", servicio);
    }

    [Fact]
    public void MauiProgram_registra_ServicioDeTemaEnLaApp_y_ya_no_el_servicio_sin_efecto()
    {
        var programa = File.ReadAllText(Path.Combine(CarpetaMaui(), "MauiProgram.cs"));

        Assert.Contains("IServicioDeTema, ServicioDeTemaEnLaApp>", programa);
        Assert.DoesNotContain("ServicioDeTemaSinEfecto", programa);
        Assert.False(File.Exists(Path.Combine(CarpetaMaui(), "Servicios", "ServicioDeTemaSinEfecto.cs")));
    }

    [Fact]
    public void Ajustes_muestra_el_Tema_con_tres_RadioButton_del_mismo_grupo_enlazados_a_EsClaro_EsOscuro_y_EsSistema()
    {
        // Como en Windows: tres opciones en un solo grupo «Tema», cada una enlazada a su bool del ViewModel, y la sección
        // nombrada con TemaEtiqueta para que tenga nombre accesible.
        var pagina = XDocument.Load(Path.Combine(CarpetaMaui(), "Vistas", "AjustesPage.xaml")).Root!;
        var radios = pagina.Descendants().Where(e => e.Name.LocalName == "RadioButton").ToList();

        Assert.Equal(3, radios.Count);
        Assert.All(radios, r => Assert.Equal("Tema", (string?)r.Attribute("GroupName")));
        Assert.Equal(
            new[] { "{Binding EsClaro, Mode=TwoWay}", "{Binding EsOscuro, Mode=TwoWay}", "{Binding EsSistema, Mode=TwoWay}" },
            radios.Select(r => (string?)r.Attribute("IsChecked")).ToArray());
        Assert.Equal(
            new[] { "{Binding ClaroTexto}", "{Binding OscuroTexto}", "{Binding SistemaTexto}" },
            radios.Select(r => (string?)r.Attribute("Content")).ToArray());
        Assert.Contains("{Binding TemaEtiqueta}", File.ReadAllText(Path.Combine(CarpetaMaui(), "Vistas", "AjustesPage.xaml")));
        Assert.True(
            radios[0].Ancestors().Any(a => (string?)a.Attribute("SemanticProperties.Description") == "{Binding TemaEtiqueta}"),
            "La sección Tema no tiene nombre accesible (SemanticProperties.Description con TemaEtiqueta).");
    }

    [Fact]
    public void App_aplica_el_tema_guardado_antes_de_la_primera_pantalla_y_no_fija_Claro()
    {
        // El tema lo lee el almacén de Ajustes (el mismo que el ViewModel) y lo aplica IServicioDeTema, al crear la ventana.
        var app = File.ReadAllText(Path.Combine(CarpetaMaui(), "App.xaml.cs"));

        Assert.DoesNotContain("AppTheme.Light", app);
        Assert.DoesNotContain("AppTheme.Dark", app);
        Assert.DoesNotContain("FORZAR_TEMA_OSCURO", app);
        Assert.Contains("GetRequiredService<ISettingsStore>()", app);
        Assert.Contains("GetRequiredService<IServicioDeTema>().Aplicar(ajustes.Tema)", app);
        Assert.Contains("Cargar(carpetaPorDefecto)", app);
        Assert.True(
            app.IndexOf("Aplicar(ajustes.Tema)", StringComparison.Ordinal) < app.IndexOf("new Window(", StringComparison.Ordinal),
            "El tema tiene que aplicarse antes de crear la ventana.");
    }

    [Fact]
    public void El_interruptor_de_forzar_el_tema_oscuro_de_depuracion_ya_no_existe()
    {
        // Lo sustituye el selector real de Ajustes: no quedan ni la propiedad de compilación ni su símbolo.
        var proyecto = File.ReadAllText(Path.Combine(CarpetaMaui(), "Firmath.App.Maui.csproj"));

        Assert.DoesNotContain("FirmathTemaOscuro", proyecto);
        Assert.DoesNotContain("FORZAR_TEMA_OSCURO", proyecto);
    }
}
