// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.RegularExpressions;
using System.Xml;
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
    private static readonly XNamespace EspacioAndroid = "http://schemas.android.com/apk/res/android";

    // {t:Token clave} (con enlace de tema) y {t:TokenClaro clave} (valor fijo de Papel).
    [GeneratedRegex(@"\{t:Token(?:Claro)?\s+(?<clave>[^}\s]+)\s*\}", RegexOptions.CultureInvariant)]
    private static partial Regex TokenEnXaml();

    // Color escrito a mano en C#: #RGB…#AARRGGBB, Colors.X, Color.X (Android), Color.FromArgb, ColorHelper.FromArgb o new Color { … }. Transparent no cuenta.
    [GeneratedRegex(@"#(?:[0-9A-Fa-f]{8}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{3})\b|Color\.FromArgb\(|ColorHelper\.FromArgb\(|\bColors\.(?!Transparent\b)[A-Z]\w*|\bColor\.(?!Transparent\b)[A-Z]\w*|new\s+(?:Android\.Graphics\.|Microsoft\.Maui\.Graphics\.)?Color\s*\{", RegexOptions.CultureInvariant)]
    private static partial Regex ColorEscritoAManoCodigoRegex();

    [GeneratedRegex(@"^#(?:[0-9A-Fa-f]{3,4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorHexadecimalRegex();

    [GeneratedRegex(@"papel real|color fijo:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MarcaDeColorRegex();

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

    private static string CarpetaRecursosAndroid() => Path.Combine(CarpetaMaui(), "Platforms", "Android", "Resources");

    private static XElement TemaDeSplash(XDocument estilos) =>
        estilos.Root!.Elements("style").Single(e => (string?)e.Attribute("name") == "Firmath.SplashTheme");

    private static string ValorDeItem(XElement tema, string nombre) =>
        tema.Elements("item").Single(e => (string?)e.Attribute("name") == nombre).Value.Trim();

    // Contraste WCAG entre dos colores #RRGGBB.
    private static double Contraste(string colorA, string colorB)
    {
        var a = Luminancia(colorA);
        var b = Luminancia(colorB);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    // Luminancia relativa WCAG de un #RRGGBB. Rechaza cualquier otro formato (p. ej. #AARRGGBB) en vez de leerlo mal.
    private static double Luminancia(string hexadecimal)
    {
        if (!Regex.IsMatch(hexadecimal, "^#[0-9A-Fa-f]{6}$"))
            throw new ArgumentException($"Se espera un color #RRGGBB y llega «{hexadecimal}».", nameof(hexadecimal));

        double Canal(int inicio)
        {
            var c = Convert.ToInt32(hexadecimal.Substring(inicio, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Canal(1) + 0.7152 * Canal(3) + 0.0722 * Canal(5);
    }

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
        // Papel sale de los recursos: la hoja y el lienzo lo leen de la paleta con Tokens.ColorClaro, y las barras con Tokens.Color.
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
        // La hoja y el lienzo pintan siempre con Papel (claro), no con el tema: por eso leen el valor claro de la paleta.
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

        Assert.Contains("Tokens.Color(\"papel\", oscuro)", barras);
        Assert.DoesNotContain("ValoresDe", barras);
        Assert.DoesNotContain("(object)", barras);
        Assert.Contains("Application.Current?.RequestedTheme", barras);
        Assert.Contains("AppearanceLightStatusBars = !oscuro", barras);
        Assert.Contains("AppearanceLightNavigationBars = !oscuro", barras);
        Assert.Contains("RequestedThemeChanged += ", barras);
        Assert.Contains("BarrasDelSistema.SeguirElTema(this)", app);
    }

    [Fact]
    public void La_pantalla_de_inicio_de_noche_es_tinta_con_el_simbolo_y_el_credito_en_blanco()
    {
        // La pantalla de inicio sigue al modo del teléfono (no al tema elegido). De noche lleva el aspecto del icono de la
        // app: fondo tinta de Papel (#1E2C6E, leído del XAML para que no se separen) con el símbolo y el crédito de
        // ATHENDAT en blanco. La barra de estado, del color del fondo, lleva los iconos claros.
        var noche = Path.Combine(CarpetaRecursosAndroid(), "values-night");
        var colores = XDocument.Load(Path.Combine(noche, "colors.xml")).Root!.Elements("color")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Value.Trim(), StringComparer.Ordinal);
        var tinta = XDocument.Load(Path.Combine(CarpetaTemas(), "Papel.xaml")).Root!.Elements()
            .Single(e => (string?)e.Attribute(EspacioXaml + "Key") == "tinta").Value.Trim();

        Assert.Equal(tinta, colores["maui_splash_color"], ignoreCase: true);
        Assert.Equal("#FFFFFF", colores["firmath_simbolo_de_arranque"], ignoreCase: true);
        Assert.Equal("#FFFFFF", colores["firmath_credito"], ignoreCase: true);

        var barra = XDocument.Load(Path.Combine(noche, "bools.xml")).Root!.Elements("bool")
            .Single(e => (string?)e.Attribute("name") == "firmath_barra_clara");
        Assert.Equal("false", barra.Value.Trim());
    }

    [Fact]
    public void El_simbolo_de_arranque_de_dia_se_pinta_con_la_tinta_de_Papel()
    {
        var tinta = XDocument.Load(Path.Combine(CarpetaTemas(), "Papel.xaml")).Root!.Elements()
            .Single(e => (string?)e.Attribute(EspacioXaml + "Key") == "tinta").Value.Trim();
        var color = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "values", "colors.xml")).Root!
            .Elements("color").Single(e => (string?)e.Attribute("name") == "firmath_simbolo_de_arranque").Value.Trim();

        Assert.Equal(tinta, color, ignoreCase: true);
    }

    [Fact]
    public void El_simbolo_de_arranque_de_noche_se_distingue_del_fondo_nocturno_con_contraste_WCAG_de_al_menos_4_5()
    {
        // Criterio WCAG 2.x: contraste entre luminancias relativas (sRGB) de al menos 4,5:1 frente al fondo de noche (tinta).
        var colores = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "values-night", "colors.xml"))
            .Root!.Elements("color")
            .ToDictionary(e => (string)e.Attribute("name")!, e => e.Value.Trim(), StringComparer.Ordinal);

        var contraste = Contraste(colores["firmath_simbolo_de_arranque"], colores["maui_splash_color"]);

        Assert.True(contraste >= 4.5, $"Contraste {contraste:F2}:1 entre el símbolo de noche y el fondo nocturno; WCAG pide al menos 4,5:1.");
    }

    [Fact]
    public void El_simbolo_de_arranque_es_un_vector_transparente_con_el_trazo_de_splash_svg()
    {
        // El PNG que MAUI genera desde splash.svg es opaco: lleva de fondo el Color de <MauiSplashScreen>. Sobre el fondo
        // nocturno se veía un cuadrado claro. El símbolo de arranque es un vector con solo el trazo de splash.svg, sin
        // fondo, y un único drawable para los dos modos: el color cambia en values-night.
        var csproj = XDocument.Load(Path.Combine(CarpetaMaui(), "Firmath.App.Maui.csproj"));
        var incluido = csproj.Descendants("MauiSplashScreen").Single().Attribute("Include")!.Value.Replace('\\', '/');
        var svg = XDocument.Load(Path.Combine(CarpetaMaui(), incluido)).Root!;
        XNamespace espacioSvg = "http://www.w3.org/2000/svg";
        var trazoSvg = svg.Elements(espacioSvg + "path").Single();

        var vector = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "drawable", "firmath_simbolo_de_arranque.xml")).Root!;
        var trazo = vector.Elements("path").Single();

        Assert.Equal("vector", vector.Name.LocalName);
        Assert.Equal(svg.Attribute("viewBox")!.Value, $"0 0 {vector.Attribute(EspacioAndroid + "viewportWidth")!.Value} {vector.Attribute(EspacioAndroid + "viewportHeight")!.Value}");
        Assert.Equal(trazoSvg.Attribute("d")!.Value, (string?)trazo.Attribute(EspacioAndroid + "pathData"));
        Assert.Equal("evenOdd", (string?)trazo.Attribute(EspacioAndroid + "fillType"));
        Assert.Equal("@color/firmath_simbolo_de_arranque", (string?)trazo.Attribute(EspacioAndroid + "fillColor"));
        Assert.False(File.Exists(Path.Combine(CarpetaRecursosAndroid(), "drawable-night", "firmath_simbolo_de_arranque.xml")));
    }

    [Fact]
    public void Antes_de_Android_12_el_icono_del_splash_compat_es_el_simbolo_de_arranque()
    {
        // Firmath.SplashTheme (values/, antes de Android 12): el icono de la pantalla de inicio compat lleva el símbolo de
        // arranque, que en modo noche se pinta de blanco.
        var estilos = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "values", "styles.xml"));

        Assert.Equal("@drawable/firmath_simbolo_de_arranque", ValorDeItem(TemaDeSplash(estilos), "windowSplashScreenAnimatedIcon"));
    }

    [Fact]
    public void Antes_de_Android_12_el_fondo_de_la_ventana_del_splash_lleva_el_simbolo_de_arranque()
    {
        // Antes del splash compat la ventana ya pinta el fondo: lleva el color del splash y, encima y centrado, el símbolo
        // de arranque, como la capa que genera MAUI (maui_splash) pero con el símbolo transparente que cambia de color de noche.
        var estilos = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "values", "styles.xml"));
        Assert.Equal("@drawable/firmath_fondo_de_arranque", ValorDeItem(TemaDeSplash(estilos), "android:windowBackground"));

        var capas = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "drawable", "firmath_fondo_de_arranque.xml")).Root!;
        var items = capas.Elements("item").ToList();

        Assert.Equal("layer-list", capas.Name.LocalName);
        Assert.Equal("opaque", (string?)capas.Attribute(EspacioAndroid + "opacity"));
        Assert.Equal(2, items.Count);
        Assert.Equal("@color/maui_splash_color", (string?)items[0].Attribute(EspacioAndroid + "drawable"));
        Assert.Equal("@drawable/firmath_simbolo_de_arranque", (string?)items[1].Attribute(EspacioAndroid + "drawable"));
        Assert.Equal("center", (string?)items[1].Attribute(EspacioAndroid + "gravity"));
    }

    [Fact]
    public void Android_12_o_posterior_usa_el_simbolo_de_arranque_reducido_a_la_mascara_circular()
    {
        // En Android 12 o posterior el icono del splash sin fondo se recorta a un círculo de 2/3 del lado. El PNG de MAUI
        // es opaco y de noche dejaba un círculo claro sobre el fondo tinta; se usa el mismo vector transparente, con un
        // margen del 17 % por lado: el punto más alejado del trazo (a 490 de 512 del centro) queda a 0,66 × 490 ≈ 323,
        // dentro del radio 341 de la máscara.
        var estilos = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "values-v31", "styles.xml"));
        Assert.Equal("@drawable/firmath_icono_de_arranque", ValorDeItem(TemaDeSplash(estilos), "windowSplashScreenAnimatedIcon"));
        // El sistema lee el atributo de plataforma; Maui.SplashTheme lo fija a maui_splash (fondo papel), así que se sobrescribe.
        Assert.Equal("@drawable/firmath_icono_de_arranque", ValorDeItem(TemaDeSplash(estilos), "android:windowSplashScreenAnimatedIcon"));

        var icono = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "drawable", "firmath_icono_de_arranque.xml")).Root!;
        Assert.Equal("inset", icono.Name.LocalName);
        Assert.Equal("@drawable/firmath_simbolo_de_arranque", (string?)icono.Attribute(EspacioAndroid + "drawable"));
        Assert.Equal("17%", (string?)icono.Attribute(EspacioAndroid + "inset"));
    }

    [Fact]
    public void Desde_Android_13_el_splash_pide_el_icono_aunque_el_lanzador_pida_solo_color()
    {
        // El lanzador de One UI pide un splash de solo color: sin esto se ve la pantalla lisa, sin símbolo ni crédito.
        var estilos = XDocument.Load(Path.Combine(CarpetaRecursosAndroid(), "values-v31", "styles.xml"));

        Assert.Equal("icon_preferred", ValorDeItem(TemaDeSplash(estilos), "android:windowSplashScreenBehavior"));
    }

    [Fact]
    public void Tokens_declara_ColorClaro_que_devuelve_el_color_claro_de_una_clave()
    {
        var tokens = File.ReadAllText(Path.Combine(CarpetaTemas(), "Tokens.cs"));

        Assert.Matches(@"public static Color ColorClaro\(string clave\)", tokens);
    }

    [Fact]
    public void Tokens_declara_Color_que_devuelve_el_color_de_una_clave_en_el_esquema_elegido()
    {
        // Las barras del sistema piden su color por esquema sin desempaquetar un object fuera de Tokens.
        var tokens = File.ReadAllText(Path.Combine(CarpetaTemas(), "Tokens.cs"));

        Assert.Matches(@"public static Color Color\(string clave, bool oscuro\)", tokens);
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
    public void Cada_color_escrito_a_mano_de_la_app_Android_es_papel_real_o_color_fijo()
    {
        // Un color escrito a mano es papel real (lo que se ve sobre la hoja o se estampa en el PDF, y no cambia con el tema) o un
        // color fijo por una razón técnica. Cuenta: un #RGB…#AARRGGBB; un Colors.X, Color.X o new Color { … } en C#; un
        // Color.FromArgb o ColorHelper.FromArgb; y un atributo de color o un Setter de color en XAML con un valor literal.
        // Transparent no cuenta. La marca «papel real» o «color fijo:» tiene que estar en un comentario: en la misma línea o en
        // el bloque de comentario contiguo que termina justo encima del elemento (XAML) o de la línea (C#). Las paletas (Temas/)
        // quedan fuera: ahí se definen los colores, no se usan.
        var sinMarca = new List<string>();
        foreach (var archivo in ArchivosDeCodigo().Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Temas{Path.DirectorySeparatorChar}")))
        {
            var lineas = File.ReadAllLines(archivo);
            var indices = archivo.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)
                ? LiteralesDeColorEnXaml(File.ReadAllText(archivo)).Select(literal => literal.Linea).ToList()
                : LiteralesDeColorEnCodigo(lineas).ToList();
            foreach (var indice in indices.Distinct())
            {
                if (!EstaMarcado(lineas, indice))
                {
                    sinMarca.Add($"{Path.GetRelativePath(CarpetaMaui(), archivo)}:{indice + 1}");
                }
            }
        }

        Assert.True(sinMarca.Count == 0, "Colores escritos a mano sin «papel real» ni «color fijo:» en un comentario: " + string.Join(", ", sinMarca));
    }

    [Theory]
    [InlineData("<Grid BackgroundColor=\"#112233\" />", true)]
    [InlineData("<Grid TextColor=\"DarkBlue\" />", true)]
    [InlineData("<Setter Property=\"Stroke\" Value=\"#112233\" />", true)]
    [InlineData("<Color x:Key=\"k\">#3D4C9B</Color>", true)]
    [InlineData("<Grid TextColor=\"{t:Token grafito}\" />", false)]
    [InlineData("<Grid BackgroundColor=\"Transparent\" />", false)]
    [InlineData("<Grid Shadow=\"{t:TokenClaro sombra-hoja}\" />", false)]
    [InlineData("<Grid Padding=\"8\" />", false)]
    public void La_guarda_de_colores_de_XAML_atrapa_lo_escrito_a_mano_y_deja_pasar_lo_de_tema(string fragmento, bool atrapado)
    {
        var xaml = $"<Grid xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\">{fragmento}</Grid>";

        Assert.Equal(atrapado, LiteralesDeColorEnXaml(xaml).Any());
    }

    [Theory]
    [InlineData("// Papel real: bloque de C#\nvar color = Colors.White;", 1, true)]
    [InlineData("var x = 1; // Papel real: en una línea de código\nvar color = Colors.White;", 1, false)]
    [InlineData("<!-- Papel real: bloque\nde varias líneas -->\n<Grid TextColor=\"#112233\" />", 2, true)]
    public void Una_marca_cuenta_solo_si_esta_en_un_bloque_de_comentario_de_lineas_enteras(string texto, int indice, bool marcado)
    {
        Assert.Equal(marcado, EstaMarcado(texto.Split('\n'), indice));
    }

    private static bool EsHexCompleto(string valor) => ColorHexadecimalRegex().IsMatch(valor.Trim());

    private static bool EsColorLiteral(string valor)
    {
        // Un bool no es un color: PalabraEnColor="False" de FranjaDeError es una opción de texto, no un color.
        var texto = valor.Trim();
        return texto.Length > 0 && !texto.StartsWith('{') && !texto.Equals("Transparent", StringComparison.OrdinalIgnoreCase)
            && !texto.Equals("True", StringComparison.OrdinalIgnoreCase) && !texto.Equals("False", StringComparison.OrdinalIgnoreCase);
    }

    private static readonly string[] PropiedadesDeColor = ["Background", "Foreground", "Fill", "Stroke", "BorderBrush", "Color"];

    private static bool EsPropiedadDeColor(string nombre) =>
        PropiedadesDeColor.Any(propiedad => nombre == propiedad || nombre.EndsWith(propiedad, StringComparison.Ordinal));

    // Un literal de color en XAML: un hex en cualquier atributo, un valor de una propiedad de color (BackgroundColor, TextColor…),
    // el Value de un Setter de color, o el texto de una hoja Color de diccionario. Cada uno con la línea (base 0) de su elemento.
    private static IEnumerable<(int Linea, string Valor)> LiteralesDeColorEnXaml(string xaml)
    {
        var documento = XDocument.Parse(xaml, LoadOptions.SetLineInfo);
        foreach (var elemento in documento.Descendants())
        {
            var linea = ((IXmlLineInfo)elemento).LineNumber - 1;
            foreach (var atributo in elemento.Attributes())
            {
                if (EsHexCompleto(atributo.Value) || (EsPropiedadDeColor(atributo.Name.LocalName) && EsColorLiteral(atributo.Value)))
                {
                    yield return (linea, atributo.Value.Trim());
                }
            }

            if (elemento.Name.LocalName == "Setter")
            {
                var propiedad = (string?)elemento.Attribute("Property") ?? string.Empty;
                var destino = ((string?)elemento.Attribute("Target") ?? string.Empty).Split('.').Last();
                var valor = (string?)elemento.Attribute("Value") ?? string.Empty;
                if ((EsPropiedadDeColor(propiedad) || EsPropiedadDeColor(destino)) && EsColorLiteral(valor))
                {
                    yield return (linea, valor.Trim());
                }
            }

            if (!elemento.HasElements)
            {
                var texto = elemento.Value.Trim();
                if (EsHexCompleto(texto) || (elemento.Name.LocalName == "Color" && EsColorLiteral(texto)))
                {
                    yield return (linea, texto);
                }
            }
        }
    }

    private static IEnumerable<int> LiteralesDeColorEnCodigo(string[] lineas)
    {
        for (var i = 0; i < lineas.Length; i++)
        {
            if (!lineas[i].TrimStart().StartsWith("//", StringComparison.Ordinal) && ColorEscritoAManoCodigoRegex().IsMatch(lineas[i]))
            {
                yield return i;
            }
        }
    }

    private static bool EstaMarcado(string[] lineas, int indice) =>
        MarcaEnComentarioDeLaLinea(lineas[indice]) || MarcaEnBloqueDeComentarioEncima(lineas, indice);

    private static bool MarcaEnComentarioDeLaLinea(string linea)
    {
        // La marca cuenta solo si va después del inicio de un comentario (// o <!--) en la misma línea.
        var marca = MarcaDeColorRegex().Match(linea);
        if (!marca.Success)
        {
            return false;
        }

        var inicios = new[] { linea.IndexOf("//", StringComparison.Ordinal), linea.IndexOf("<!--", StringComparison.Ordinal) }
            .Where(k => k >= 0);
        return inicios.Any(k => k < marca.Index);
    }

    private static bool MarcaEnBloqueDeComentarioEncima(string[] lineas, int indice)
    {
        // El bloque de comentario contiguo que termina en la línea de encima: // seguidas, o un <!-- … --> de líneas enteras.
        var j = indice - 1;
        if (j < 0)
        {
            return false;
        }

        var encima = lineas[j].Trim();
        if (encima.StartsWith("//", StringComparison.Ordinal))
        {
            for (; j >= 0 && lineas[j].Trim().StartsWith("//", StringComparison.Ordinal); j--)
            {
                if (MarcaDeColorRegex().IsMatch(lineas[j]))
                {
                    return true;
                }
            }

            return false;
        }

        if (encima.EndsWith("-->", StringComparison.Ordinal))
        {
            var inicio = j;
            while (inicio >= 0 && !lineas[inicio].Contains("<!--", StringComparison.Ordinal))
            {
                inicio--;
            }

            if (inicio < 0 || !lineas[inicio].Trim().StartsWith("<!--", StringComparison.Ordinal))
            {
                return false;
            }

            for (var k = inicio; k <= j; k++)
            {
                if (MarcaDeColorRegex().IsMatch(lineas[k]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    [Theory]
    [InlineData("ColocarPage.xaml", "BackgroundColor=\"{t:TokenClaro papel-hoja}\"")]
    [InlineData("CrearFirmaPage.xaml", "BackgroundColor=\"{t:TokenClaro papel-hoja}\"")]
    [InlineData("FirmadoPage.xaml", "BackgroundColor=\"{t:TokenClaro papel-hoja}\"")]
    [InlineData("FirmadoPage.xaml", "Color=\"{t:TokenClaro tinta}\"")]
    [InlineData("FirmadoPage.xaml", "Color=\"{t:TokenClaro grafito}\"")]
    [InlineData("FirmadoPage.xaml", "Color=\"{t:TokenClaro sello-valido}\"")]
    [InlineData("FirmadoPage.xaml", "TextColor=\"{t:TokenClaro sello-valido}\"")]
    [InlineData("CrearFirmaPage.xaml", "Stroke=\"{StaticResource pliegue-papel}\"")]
    [InlineData("CrearFirmaPage.xaml", "Value=\"{StaticResource tinta-papel}\"")]
    [InlineData("CrearFirmaPage.xaml", "TextColor=\"{t:TokenClaro tinta}\"")]
    [InlineData("CrearFirmaPage.xaml", "TextColor=\"{t:TokenClaro grafito-suave}\"")]
    [InlineData("BienvenidaPage.xaml", "BackgroundColor=\"{t:TokenClaro papel-hoja}\"")]
    [InlineData("BienvenidaPage.xaml", "Stroke=\"{StaticResource pliegue-papel}\"")]
    [InlineData("BienvenidaPage.xaml", "Stroke=\"{StaticResource tinta-papel}\"")]
    [InlineData("BienvenidaPage.xaml", "Stroke=\"{StaticResource sello-papel}\"")]
    [InlineData("BienvenidaPage.xaml", "TextColor=\"{t:TokenClaro grafito}\"")]
    public void Los_elementos_de_papel_real_usan_TokenClaro(string archivo, string atributo)
    {
        // Lo que se ve sobre el papel (la apariencia de Colocar y Crear firma, la hoja firmada, su firma y su sello) sale con el valor
        // fijo de Papel y no con el enlace de tema: en Oscuro sigue claro.
        var xaml = File.ReadAllText(Path.Combine(CarpetaMaui(), "Vistas", archivo));

        Assert.Contains(atributo, xaml);
    }

    [Theory]
    [InlineData("ColocarPage.xaml")]
    [InlineData("CrearFirmaPage.xaml")]
    [InlineData("FirmadoPage.xaml")]
    [InlineData("BienvenidaPage.xaml")]
    public void Cada_uso_de_TokenClaro_en_una_vista_lleva_su_comentario_papel_real(string archivo)
    {
        // Cada elemento de papel real con TokenClaro va con su comentario «Papel real» justo encima: sin él, el uso parece un
        // descuido en vez de una decisión. Se cuenta a nivel de archivo: los comentarios no pueden ser menos que los usos.
        var xaml = File.ReadAllText(Path.Combine(CarpetaMaui(), "Vistas", archivo));
        var usos = Regex.Matches(xaml, @"\{t:TokenClaro\s").Count;
        var comentarios = Regex.Matches(xaml, "Papel real", RegexOptions.IgnoreCase).Count;

        Assert.True(usos > 0 && comentarios >= usos, $"{archivo}: {usos} usos de TokenClaro y {comentarios} comentarios «Papel real».");
    }

    [Fact]
    public void Tokens_claro_es_una_extension_fija_que_devuelve_el_valor_de_Papel_sin_enlace_de_tema()
    {
        // {t:TokenClaro clave} es el papel real: el valor de Papel tal cual, sin AppThemeBinding, para que no cambie con el tema.
        var extension = File.ReadAllText(Path.Combine(CarpetaTemas(), "TokenClaro.cs"));

        Assert.Contains(": IMarkupExtension<Color>", extension);
        Assert.Contains("Tokens.ColorClaro(Clave)", extension);
        Assert.DoesNotContain("AppThemeBinding", extension);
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
    public void Los_segmentos_del_Tema_usan_un_estilo_con_plantilla_hecha_solo_de_tokens()
    {
        // El Tema es un control segmentado: cada opción es un RadioButton sin círculo, en su columna, y el elegido lleva el
        // texto sobre-tinta encima del indicador tinta. Los colores salen de tokens, no del acento nativo de Android.
        var pagina = XDocument.Load(Path.Combine(CarpetaMaui(), "Vistas", "AjustesPage.xaml")).Root!;
        var radios = pagina.Descendants().Where(e => e.Name.LocalName == "RadioButton").ToList();
        Assert.Equal(3, radios.Count);
        Assert.All(radios, r => Assert.Equal("{StaticResource segmento-tema}", (string?)r.Attribute("Style")));
        Assert.Equal(new[] { null, "1", "2" }, radios.Select(r => (string?)r.Attribute("Grid.Column")).ToArray());

        var estilos = XDocument.Load(Path.Combine(CarpetaTemas(), "Estilos.xaml")).Root!;
        var estilo = estilos.Descendants().Single(e => e.Name.LocalName == "Style" && (string?)e.Attribute(EspacioXaml + "Key") == "segmento-tema");
        Assert.Equal("RadioButton", (string?)estilo.Attribute("TargetType"));
        var plantilla = estilo.Descendants().Single(e => e.Name.LocalName == "ControlTemplate");

        // El texto cambia de color con el estado Checked del RadioButton.
        var marcado = estilo.Descendants().Single(e => e.Name.LocalName == "VisualState" && (string?)e.Attribute(EspacioXaml + "Name") == "Checked");
        var colorMarcado = marcado.Descendants().Single(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == "TextColor");
        Assert.Equal("{t:Token sobre-tinta}", (string?)colorMarcado.Attribute("Value"));

        // Área táctil de 48 dp como mínimo, en el estilo y en la raíz de la plantilla.
        var alto = estilo.Elements().Single(s => s.Name.LocalName == "Setter" && (string?)s.Attribute("Property") == "MinimumHeightRequest");
        Assert.Equal("48", (string?)alto.Attribute("Value"));
        Assert.Equal("48", (string?)plantilla.Elements().Single().Attribute("MinimumHeightRequest"));

        // El texto lo anuncia el propio RadioButton (con su nombre y si está marcado): la etiqueta interna se oculta del árbol de accesibilidad.
        var etiqueta = plantilla.Descendants().Single(e => e.Name.LocalName == "Label");
        Assert.Equal("False", (string?)etiqueta.Attribute("AutomationProperties.IsInAccessibleTree"));

        // Ningún atributo de color del estilo ni de su plantilla, ni el Value de un Setter de color, lleva un valor escrito a mano.
        // Transparent sí vale: no es una decisión de color.
        var valores = new List<(string Nombre, string Valor)>();
        foreach (var elemento in estilo.DescendantsAndSelf())
        {
            foreach (var atributo in elemento.Attributes().Where(a => EsNombreDeColor(a.Name.LocalName)))
            {
                valores.Add((atributo.Name.LocalName, atributo.Value));
            }

            if (elemento.Name.LocalName == "Setter" && EsNombreDeColor((string?)elemento.Attribute("Property") ?? string.Empty))
            {
                valores.Add(((string)elemento.Attribute("Property")!, (string?)elemento.Attribute("Value") ?? string.Empty));
            }
        }

        Assert.NotEmpty(valores);
        Assert.All(valores, v => Assert.True(
            v.Valor.StartsWith("{t:Token", StringComparison.Ordinal)
            || v.Valor.StartsWith("{TemplateBinding", StringComparison.Ordinal)
            || v.Valor == "Transparent",
            $"Color escrito a mano en el estilo de los segmentos: {v.Nombre}=\"{v.Valor}\""));
    }

    [Fact]
    public void El_indicador_del_Tema_es_de_tinta_y_se_desliza_con_animacion_al_segmento_elegido()
    {
        // El indicador (IndicadorDeTema) va detrás de los segmentos, en la columna 0, y el código lo desliza con
        // TranslateToAsync al cambiar de opción; al cambiar el ancho, lo coloca sin animar.
        var pagina = XDocument.Load(Path.Combine(CarpetaMaui(), "Vistas", "AjustesPage.xaml")).Root!;
        var indicador = pagina.Descendants().Single(e => (string?)e.Attribute(EspacioXaml + "Name") == "IndicadorDeTema");
        Assert.Equal("{t:Token tinta}", (string?)indicador.Attribute("BackgroundColor"));
        Assert.Equal("False", (string?)indicador.Attribute("AutomationProperties.IsInAccessibleTree"));
        Assert.True(indicador.ElementsAfterSelf().Count(e => e.Name.LocalName == "RadioButton") == 3, "El indicador debe ir antes (detrás) de los tres segmentos.");

        var codigo = File.ReadAllText(Path.Combine(CarpetaMaui(), "Vistas", "AjustesPage.xaml.cs"));
        Assert.Contains("IndicadorDeTema.TranslateToAsync(", codigo);
        Assert.Contains("Easing.CubicOut", codigo);
        var segmentos = pagina.Descendants().Single(e => (string?)e.Attribute(EspacioXaml + "Name") == "SegmentosDeTema");
        Assert.Equal("AlCambiarElAnchoDelTema", (string?)segmentos.Attribute("SizeChanged"));
        Assert.Contains("void AlCambiarElAnchoDelTema(", codigo);
        Assert.Contains("void AlElegirTema(", codigo);
    }

    private static bool EsNombreDeColor(string nombre) =>
        nombre is "Fill" or "Stroke" or "TextColor" or "BackgroundColor" or "BorderColor" or "Color" or "Background" or "Foreground"
        || nombre.EndsWith("Color", StringComparison.Ordinal);

    [Fact]
    public void App_aplica_el_tema_guardado_antes_de_la_primera_pantalla_y_no_fija_Claro()
    {
        // El tema lo lee el almacén de Ajustes (el mismo que el ViewModel) y lo aplica IServicioDeTema, al crear la ventana.
        // Si el archivo no se puede leer, CargarOPredeterminados da Sistema y el arranque sigue: lo prueba ExtensionesDeAlmacenDeAjustesTests.
        var app = File.ReadAllText(Path.Combine(CarpetaMaui(), "App.xaml.cs"));

        Assert.DoesNotContain("AppTheme.Light", app);
        Assert.DoesNotContain("AppTheme.Dark", app);
        Assert.DoesNotContain("FORZAR_TEMA_OSCURO", app);
        Assert.Contains("GetRequiredService<ISettingsStore>()", app);
        Assert.Contains("GetRequiredService<IServicioDeTema>().Aplicar(tema)", app);
        Assert.Contains("CargarOPredeterminados(carpetaPorDefecto)", app);
        Assert.True(
            app.IndexOf("Aplicar(tema)", StringComparison.Ordinal) < app.IndexOf("new Window(", StringComparison.Ordinal),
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
