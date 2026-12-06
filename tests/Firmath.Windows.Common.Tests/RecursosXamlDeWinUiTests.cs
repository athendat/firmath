// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Firmath.Windows.Common.Tests;

/// <summary>
/// Guardas sobre los diccionarios de recursos de la app WinUI: un recurso que falta en un tema o de
/// tipo equivocado no falla al compilar, sino al cargar la página o al arrancar. Los dos temas, Papel y Papel nocturno,
/// tienen las mismas claves; el tema lo decide la ventana y no se cambia en otro sitio (#53, #2).
/// </summary>
public sealed partial class RecursosXamlDeWinUiTests
{
    private static readonly XNamespace EspacioXaml = "http://schemas.microsoft.com/winfx/2006/xaml";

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
            .Where(e => e.Attribute(EspacioXaml + "Key") is not null)
            .ToDictionary(e => (string)e.Attribute(EspacioXaml + "Key")!, e => e.Name.LocalName);

    [Fact]
    public void La_app_tiene_los_temas_Papel_y_Papel_nocturno_y_sigue_al_sistema()
    {
        // Los dos diccionarios de tema son Papel (claro) y Papel nocturno (oscuro). Ninguno de los dos se fija en App.xaml:
        // el tema lo decide la ventana (#53), y sin RequestedTheme la app sigue al sistema por defecto.
        var app = XDocument.Load(Path.Combine(CarpetaWinUi(), "App.xaml")).Root!;
        var temas = app.Descendants()
            .Where(e => e.Name.LocalName == "ResourceDictionary" && e.Attribute(EspacioXaml + "Key") is not null)
            .ToDictionary(e => (string)e.Attribute(EspacioXaml + "Key")!, e => (string?)e.Attribute("Source"));

        Assert.Equal("ms-appx:///Temas/Papel.xaml", temas["Light"]);
        Assert.Equal("ms-appx:///Temas/PapelNocturno.xaml", temas["Dark"]);
        Assert.Null(app.Attribute("RequestedTheme"));
        Assert.False(File.Exists(Path.Combine(CarpetaWinUi(), "Temas", "ComoWindowsClaro.xaml")));
    }

    [Fact]
    public void Papel_y_Papel_nocturno_tienen_exactamente_las_mismas_claves_x_Key()
    {
        // Un token que falta en un tema se nota al cambiar de tema, no al compilar: las dos paletas tienen las mismas claves.
        var claro = Claves("Temas/Papel.xaml").Keys.ToHashSet();
        var oscuro = Claves("Temas/PapelNocturno.xaml").Keys.ToHashSet();

        Assert.Empty(claro.Except(oscuro));
        Assert.Empty(oscuro.Except(claro));
    }

    [Fact]
    public void Los_colores_de_acento_de_tinta_estan_en_los_recursos_de_la_app_antes_de_los_controles()
    {
        // Fluent lee el acento una vez, la primera vez que un control usa sus pinceles: el acento de tinta va en los
        // recursos de la propia app (no en un diccionario de tema ni en uno fusionado), así que ya está al arrancar.
        var app = XDocument.Load(Path.Combine(CarpetaWinUi(), "App.xaml")).Root!;
        var recursosDeLaApp = app.Element(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml/presentation") + "Application.Resources")!
            .Element(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml/presentation") + "ResourceDictionary")!
            .Elements(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml/presentation") + "Color")
            .Select(e => (string?)e.Attribute(EspacioXaml + "Key"))
            .ToHashSet();

        Assert.Contains("SystemAccentColor", recursosDeLaApp);
        Assert.Contains("SystemAccentColorDark1", recursosDeLaApp);
        Assert.Contains("SystemAccentColorDark2", recursosDeLaApp);
    }

    [Fact]
    public void La_tinta_de_marca_es_el_azul_de_FIRMATH_y_no_depende_del_acento()
    {
        var raiz = XDocument.Load(Path.Combine(CarpetaWinUi(), "Temas", "Papel.xaml")).Root!;
        var color = raiz.Elements().Single(e => (string?)e.Attribute(EspacioXaml + "Key") == "tinta-marca-color");
        var pincel = raiz.Elements().Single(e => (string?)e.Attribute(EspacioXaml + "Key") == "tinta-marca");

        Assert.Equal("Color", color.Name.LocalName);
        Assert.Equal("#1E2C6E", color.Value.Trim(), ignoreCase: true);
        Assert.Equal("SolidColorBrush", pincel.Name.LocalName);
        Assert.Equal("{StaticResource tinta-marca-color}", (string?)pincel.Attribute("Color"));
    }

    [Fact]
    public void Cada_recurso_propio_que_usa_el_XAML_existe_en_los_diccionarios()
    {
        // Lo que no depende del tema puede estar en cualquier XAML de la app (Tokens.xaml, App.xaml y los recursos locales
        // de las páginas). Lo que depende del tema tiene que estar en Papel.
        var temas = Claves("Temas/Papel.xaml").Keys.ToHashSet();
        var definidos = ArchivosXaml()
            .Where(f => !f.EndsWith($"{Path.DirectorySeparatorChar}Temas{Path.DirectorySeparatorChar}Papel.xaml", StringComparison.Ordinal))
            .SelectMany(f => XDocument.Load(f).Descendants())
            .Select(e => (string?)e.Attribute(EspacioXaml + "Key"))
            .OfType<string>()
            .ToHashSet();

        var faltan = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            foreach (Match m in ReferenciaRegex().Matches(File.ReadAllText(archivo)))
            {
                var clave = m.Groups["clave"].Value;

                // Las claves en minúscula son de FIRMATH; las de Fluent (PascalCase) las pone el SDK.
                if (EsPropia(clave) && !definidos.Contains(clave) && !temas.Contains(clave))
                {
                    faltan.Add($"{Path.GetFileName(archivo)}: {clave}");
                }
            }
        }

        Assert.Empty(faltan);
    }

    [Fact]
    public void Ningun_codigo_de_la_app_crea_XamlControlsResources_en_tiempo_de_ejecucion()
    {
        // Recrear los recursos de Fluent con la ventana abierta hace que la app se cierre al cambiar de tema (#2).
        var culpables = CodigoDeLaApp()
            .Where(f => File.ReadAllText(f).Contains("new XamlControlsResources(", StringComparison.Ordinal))
            .Select(Path.GetFileName);

        Assert.Empty(culpables);
    }

    [Fact]
    public void Solo_la_ventana_principal_asigna_RequestedTheme_y_una_sola_vez()
    {
        // El tema es un solo interruptor (#53): RequestedTheme de la raíz de MainWindow, una asignación por cambio. Asignarlo
        // en otro sitio, o repetirlo, es el cambio de tema con la ventana abierta que cerró la app (#2).
        var asignaciones = CodigoDeLaApp()
            .Select(f => (Archivo: Path.GetFileName(f), Veces: Regex.Matches(File.ReadAllText(f), @"\bRequestedTheme\s*=").Count))
            .Where(a => a.Veces > 0)
            .ToList();

        Assert.Equal([("MainWindow.xaml.cs", 1)], asignaciones);
    }

    [Fact]
    public void La_Mesa_define_las_medidas_de_la_fila_y_de_la_zona_como_recursos_Double()
    {
        var recursos = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "MesaPage.xaml")).Descendants()
            .Where(e => e.Attribute(EspacioXaml + "Key") is not null)
            .ToDictionary(e => (string)e.Attribute(EspacioXaml + "Key")!, e => (e.Name.LocalName, e.Value.Trim()));

        Assert.Equal(("Double", "56"), recursos["alto-fila-reciente"]);
        Assert.Equal(("Double", "280"), recursos["alto-zona-con-recientes"]);
        Assert.Equal(("Double", "420"), recursos["alto-zona-sin-recientes"]);
        // El margen del diseño (padding 40px 56px) y sin ancho máximo: la Mesa ocupa todo el ancho junto a la barra. Vive en
        // Tokens porque Crear firma usa el mismo.
        var tokens = XDocument.Load(Path.Combine(CarpetaWinUi(), "Temas", "Tokens.xaml")).Root!.Elements()
            .Single(e => (string?)e.Attribute(EspacioXaml + "Key") == "margen-de-la-mesa");
        Assert.Equal(("Thickness", "56,40,56,40"), (tokens.Name.LocalName, tokens.Value.Trim()));
    }

    [Fact]
    public void Create_signature_uses_the_Mesa_margin_without_max_width_and_a_fixed_height_preview()
    {
        // Con un ancho máximo, Dibujar e Imagen (más estrechas que Escribir) se corrían a la derecha y la pantalla saltaba al
        // cambiar de pestaña; y la vista previa, sin alto fijo, empujaba todo hacia abajo al empezar a dibujar.
        var elements = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "CrearFirmaPage.xaml")).Descendants().ToList();
        var content = elements.Single(e => e.Name.LocalName == "ScrollViewer").Elements().Single();

        Assert.Equal("{StaticResource margen-de-la-mesa}", (string?)content.Attribute("Padding"));
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "Grid" && e.Attribute("MaxWidth") is not null);
        var preview = elements.Single(e => e.Name.LocalName == "Image" && (string?)e.Attribute(EspacioXaml + "Name") == "Previa").Parent!;
        Assert.NotNull(preview.Attribute("Height"));
    }

    [Theory]
    [InlineData("MesaPage.xaml")]
    [InlineData("VerificarPage.xaml")]
    [InlineData("CertificadosPage.xaml")]
    [InlineData("AjustesPage.xaml")]
    public void Las_pantallas_de_la_barra_usan_la_cabecera_comun(string pagina)
    {
        // El título de 34, la línea de debajo y la acción se deciden en CabeceraDeSeccion: ninguna pantalla de la barra
        // pinta su propio título con display (40) o titulo.
        var elementos = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", pagina)).Descendants().ToList();

        Assert.Single(elementos, e => e.Name.LocalName == "CabeceraDeSeccion");
        Assert.DoesNotContain(elementos, e => e.Name.LocalName == "TextBlock"
            && (string?)e.Attribute("Text") == "{x:Bind ViewModel.Titulo}");
    }

    [Theory]
    [InlineData("MesaPage.xaml")]
    [InlineData("VerificarPage.xaml")]
    [InlineData("CertificadosPage.xaml")]
    public void Las_pantallas_de_la_barra_no_limitan_el_ancho_del_contenido(string pagina)
    {
        // El diseño solo pone margen: el contenido ocupa todo el ancho junto a la barra, no una columna centrada.
        var raiz = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", pagina)).Descendants()
            .First(e => e.Name.LocalName == "ScrollViewer").Elements().First();

        Assert.Null(raiz.Attribute("MaxWidth"));
        Assert.Contains("margen-de-", (string?)raiz.Attribute("Padding"), StringComparison.Ordinal);
    }

    [Fact]
    public void Las_plantillas_de_WinUI_no_fijan_la_misma_propiedad_desde_dos_grupos_de_estados()
    {
        // Si dos VisualStateGroup de un mismo ControlTemplate fijan el mismo Target, se pisan: al salir de un estado, la
        // propiedad vuelve al valor base y no al del otro grupo. Así perdía el relleno «segmento» al apartar el ratón (#54),
        // y así perdía el borde la tarjeta elegida en Crear firma (#62). La guarda recorre todos los XAML de la app WinUI.
        var culpables = new List<string>();
        var plantillasConDosGrupos = 0;
        foreach (var archivo in ArchivosXaml())
        {
            foreach (var plantilla in XDocument.Load(archivo).Descendants().Where(e => e.Name.LocalName == "ControlTemplate"))
            {
                var destinosPorGrupo = plantilla.Descendants()
                    .Where(e => e.Name.LocalName == "VisualStateGroup")
                    .Select(g => g.Descendants()
                        .Where(e => e.Name.LocalName == "Setter" && e.Attribute("Target") is not null)
                        .Select(s => (string)s.Attribute("Target")!)
                        .ToHashSet())
                    .ToList();

                if (destinosPorGrupo.Count >= 2)
                {
                    plantillasConDosGrupos++;
                }

                for (var i = 0; i < destinosPorGrupo.Count; i++)
                {
                    for (var j = i + 1; j < destinosPorGrupo.Count; j++)
                    {
                        foreach (var destino in destinosPorGrupo[i].Intersect(destinosPorGrupo[j]))
                        {
                            culpables.Add($"{Path.GetFileName(archivo)}: {destino}");
                        }
                    }
                }
            }
        }

        // Si «segmento» sale de los XAML, la prueba no debe pasar por no encontrar nada que mirar.
        Assert.True(plantillasConDosGrupos > 0, "Ningún XAML de la app WinUI tiene una plantilla con dos grupos de estados.");
        Assert.Empty(culpables);
    }

    [Fact]
    public void Cada_color_escrito_a_mano_de_la_app_WinUI_es_papel_real_o_color_fijo()
    {
        // Un color escrito a mano es papel real (lo que se ve sobre la hoja o se estampa en el PDF, y no cambia con el tema) o un
        // color fijo por una razón técnica (el acento de Fluent, el respaldo de Mica, el respaldo de un color del esquema). Cuenta
        // como escrito a mano: un #RGB, #RGBA, #RRGGBB o #AARRGGBB; un nombre de color (White, Black…) como valor de un atributo de
        // color o de un Setter de color; un Color con texto en un diccionario; Colors.Nombre o Microsoft.UI.Colors.Nombre en C#;
        // Color.FromArgb, ColorHelper.FromArgb o new Color { … }. Transparent no cuenta: no es una decisión de color, así que se
        // deja fuera de la guarda. La marca «papel real» o «color fijo:» tiene que estar en un comentario: en la misma línea, o en
        // el bloque de comentario contiguo que termina justo encima del elemento (XAML) o de la línea (C#). Una línea de código
        // entre medias rompe la asociación.
        var sinMarca = new List<string>();
        foreach (var archivo in FuentesDeLaApp())
        {
            var lineas = File.ReadAllLines(archivo);
            var indices = archivo.EndsWith(".xaml", StringComparison.Ordinal)
                ? LiteralesDeColorEnXaml(File.ReadAllText(archivo)).Select(literal => literal.Linea).ToList()
                : LiteralesDeColorEnCodigo(lineas).ToList();
            foreach (var indice in indices.Distinct())
            {
                if (!EstaMarcado(lineas, indice))
                {
                    sinMarca.Add($"{Path.GetFileName(archivo)}:{indice + 1}");
                }
            }
        }

        Assert.True(sinMarca.Count == 0, "Colores escritos a mano sin «papel real» ni «color fijo:» en un comentario: " + string.Join(", ", sinMarca));
    }

    [Theory]
    [InlineData("<Grid TintColor=\"#112233\" />", true)]
    [InlineData("<Grid PlaceholderForeground=\"DarkBlue\" />", true)]
    [InlineData("<Grid Foreground=\"Ivory\" />", true)]
    [InlineData("<Setter Property=\"Background\" Value=\"WhiteSmoke\" />", true)]
    [InlineData("<Setter Target=\"Raiz.Background\" Value=\"#112233\" />", true)]
    [InlineData("<Color x:Key=\"k\">#3D4C9B</Color>", true)]
    [InlineData("<Grid Foreground=\"{ThemeResource grafito}\" />", false)]
    [InlineData("<Grid Background=\"Transparent\" />", false)]
    [InlineData("<Setter Target=\"Raiz.Background\" Value=\"{ThemeResource papel}\" />", false)]
    [InlineData("<Setter Property=\"Width\" Value=\"8\" />", false)]
    public void La_guarda_de_colores_de_XAML_atrapa_lo_escrito_a_mano_y_deja_pasar_lo_de_tema(string fragmento, bool atrapado)
    {
        // Un fragmento de la app dentro de un Grid con el espacio x: declarado, para que el XML sea válido.
        var xaml = $"<Grid xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">{fragmento}</Grid>";

        Assert.Equal(atrapado, LiteralesDeColorEnXaml(xaml).Any());
    }

    [Theory]
    [InlineData("<!-- Papel real: bloque de una línea -->\n<Grid Foreground=\"Ivory\" />", 1, true)]
    [InlineData("<!-- Papel real: bloque\nde varias líneas -->\n<Grid Foreground=\"Ivory\" />", 2, true)]
    [InlineData("<Grid Background=\"Transparent\" /> <!-- Papel real: en una línea de código -->\n<Grid Foreground=\"Ivory\" />", 1, false)]
    [InlineData("// Papel real: bloque de C#\nvar color = Colors.Black;", 1, true)]
    [InlineData("var x = 1; // Papel real: en una línea de código\nvar color = Colors.Black;", 1, false)]
    public void Una_marca_cuenta_solo_si_esta_en_un_bloque_de_comentario_de_lineas_enteras(string texto, int indice, bool marcado)
    {
        Assert.Equal(marcado, EstaMarcado(texto.Split('\n'), indice));
    }

    [Fact]
    public void Colocar_pone_la_hoja_y_el_recuadro_en_papel_claro()
    {
        // La hoja de Colocar (el Grid «Hoja»: el PDF, las firmas que ya están y el recuadro de colocación) va en papel claro
        // con RequestedTheme="Light" como atributo estático, para que sus recursos de tema salgan del diccionario Papel con
        // cualquier tema (#55).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "ColocarPage.xaml"));
        AfirmarEnPapelClaro(ElementoConNombre(xaml, "Hoja"));
        AfirmarEnPapelClaro(ElementoConNombre(xaml, "Recuadro"));
    }

    [Fact]
    public void Firmado_pone_la_hoja_firmada_en_papel_claro()
    {
        // La hoja firmada de Firmado (el trazo con su tinta y el sello) va en papel claro, como la de Colocar (#55).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "FirmadoPage.xaml"));
        AfirmarEnPapelClaro(ElementoConNombre(xaml, "Trazo"));
        AfirmarEnPapelClaro(ElementoConNombre(xaml, "Sello"));
    }

    [Fact]
    public void Confirmar_muestra_la_apariencia_de_la_firma_en_papel_claro()
    {
        // La apariencia de la firma en Confirmar es la vista previa de la firma: va en papel claro, como en Crear firma (#55).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "ConfirmarPage.xaml"));
        var apariencia = xaml.Descendants().Single(e => e.Name.LocalName == "Image"
            && ((string?)e.Attribute("Source") ?? "").Contains("AparienciaPng", StringComparison.Ordinal));
        AfirmarEnPapelClaro(apariencia);
        AfirmarFondoDePapel(apariencia);
    }

    [Fact]
    public void Crear_firma_pone_el_lienzo_y_la_vista_previa_en_papel_claro()
    {
        // El lienzo donde se dibuja la firma y la vista previa van en papel claro, con tinta oscura fija en los dos temas (#55).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "CrearFirmaPage.xaml"));
        AfirmarEnPapelClaro(ElementoConNombre(xaml, "Lienzo"));
        AfirmarEnPapelClaro(ElementoConNombre(xaml, "Previa"));
        AfirmarFondoDePapel(ElementoConNombre(xaml, "Previa"));
    }

    [Fact]
    public void Crear_firma_muestra_las_tres_letras_en_papel_claro()
    {
        // Las tres muestras de letra (Caveat, Nothing You Could Do y Reenie Beanie) son la firma escrita sobre papel: cada tarjeta
        // va en papel claro, para que la tinta de marca se lea oscura con cualquier tema (#55).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "CrearFirmaPage.xaml"));
        var muestras = xaml.Descendants()
            .Where(e => e.Name.LocalName == "RadioButton" && (string?)e.Attribute("Style") == "{StaticResource EstiloRadio}")
            .ToList();

        Assert.Equal(3, muestras.Count);
        foreach (var muestra in muestras)
        {
            AfirmarEnPapelClaro(muestra);
        }
    }

    [Fact]
    public void En_XAML_RequestedTheme_solo_es_Light_estatico_en_elementos_de_papel()
    {
        // En XAML el único RequestedTheme permitido es el «Light» estático de un elemento de papel real (#55). Un RequestedTheme
        // con otro valor, un Setter de RequestedTheme (en un estilo, cambiaría el tema de todo lo que lo use) o cualquiera en
        // App.xaml o MainWindow.xaml sería un segundo interruptor de tema (#53). Y cada elemento con RequestedTheme="Light" lleva
        // justo encima un comentario que empieza por «Papel real», para que se sepa por qué no sigue al tema.
        var culpables = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            var nombre = Path.GetFileName(archivo);
            foreach (var elemento in XDocument.Load(archivo).Descendants())
            {
                if (elemento.Name.LocalName == "Setter" && (string?)elemento.Attribute("Property") == "RequestedTheme")
                {
                    culpables.Add($"{nombre}: Setter de RequestedTheme");
                }

                var valor = (string?)elemento.Attribute("RequestedTheme");
                if (valor is null)
                {
                    continue;
                }

                if (valor != "Light" || nombre is "App.xaml" or "MainWindow.xaml")
                {
                    culpables.Add($"{nombre}: RequestedTheme=\"{valor}\"");
                }
                else if (!(elemento.PreviousNode is XComment comentario && comentario.Value.Trim().StartsWith("Papel real", StringComparison.Ordinal)))
                {
                    culpables.Add($"{nombre}: {elemento.Name.LocalName} con RequestedTheme=\"Light\" sin «Papel real» justo encima");
                }
            }
        }

        Assert.True(culpables.Count == 0, "RequestedTheme fuera de lo permitido: " + string.Join(", ", culpables));
    }

    [Fact]
    public void Colocar_muestra_la_tarjeta_Tu_firma_en_papel_claro()
    {
        // La tarjeta «Tu firma» del panel lateral enseña la apariencia sobre papel: va en papel claro, como la hoja (#55).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "ColocarPage.xaml"));
        var tarjeta = xaml.Descendants().Single(e => e.Name.LocalName == "Image"
            && ((string?)e.Attribute("Source") ?? "").Contains("AparienciaPng", StringComparison.Ordinal)
            && e.Ancestors().Any(a => (string?)a.Attribute("Height") == "76"));
        AfirmarEnPapelClaro(tarjeta);
        AfirmarFondoDePapel(tarjeta);
    }

    [Fact]
    public void Colocar_pone_el_panel_de_la_derecha_en_un_ScrollViewer_con_los_botones_al_fondo()
    {
        // Con 1024 × 640 el panel de la derecha no cabe: el ScrollViewer lo desplaza entero. Los botones van en la fila «*»
        // de la rejilla, con VerticalAlignment="Bottom": el ScrollViewer mide su contenido sin límite, así que la fila no se
        // aplasta (la de «Continuar» mide su alto natural) y, si sobra alto, los botones se pegan al fondo (#37).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "ColocarPage.xaml"));
        var panel = xaml.Descendants().Single(e => e.Name.LocalName == "Border" && (string?)e.Attribute("Grid.Column") == "2");
        var desplazable = panel.Elements().Single();
        Assert.Equal("ScrollViewer", desplazable.Name.LocalName);
        Assert.Equal("Auto", (string?)desplazable.Attribute("VerticalScrollBarVisibility"));
        Assert.Equal("Disabled", (string?)desplazable.Attribute("HorizontalScrollBarVisibility"));

        var rejilla = desplazable.Elements().Single();
        Assert.Equal("Grid", rejilla.Name.LocalName);
        var boton = rejilla.Descendants().Single(e => (string?)e.Attribute("Content") == "{x:Bind ViewModel.ContinuarTexto}");
        var contenedor = boton.Ancestors().First(e => e.Attribute("Grid.Row") is not null);
        Assert.Same(rejilla, contenedor.Parent);
        Assert.Equal("Bottom", (string?)contenedor.Attribute("VerticalAlignment"));
    }

    [Fact]
    public void Continuar_de_Colocar_mide_al_menos_40_de_alto()
    {
        // El botón principal de Colocar tiene que poder pulsarse a 1024 × 640: 40 px de alto como mínimo (#37).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "ColocarPage.xaml"));
        var boton = xaml.Descendants().Single(e => (string?)e.Attribute("Content") == "{x:Bind ViewModel.ContinuarTexto}");
        var minimo = (string?)boton.Attribute("MinHeight") ?? (string?)boton.Attribute("Height") ?? "0";
        Assert.True(double.Parse(minimo, CultureInfo.InvariantCulture) >= 40, $"«Continuar» mide {minimo}, debe medir al menos 40.");
    }

    [Fact]
    public void Ningun_TextBlock_con_MaxWidth_va_directo_en_un_StackPanel_horizontal()
    {
        // Un TextBlock dentro de un StackPanel horizontal no tiene ancho acotado: MaxWidth no lo parte y el texto se corta
        // por el borde de la tarjeta. Va en una Grid de columnas con TextWrapping="Wrap" (#37).
        var infractores = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            var xaml = XDocument.Load(archivo, LoadOptions.SetLineInfo);
            foreach (var texto in xaml.Descendants().Where(e => e.Name.LocalName == "TextBlock" && e.Attribute("MaxWidth") is not null))
            {
                var padre = texto.Parent;
                if (padre is not null && padre.Name.LocalName == "StackPanel" && (string?)padre.Attribute("Orientation") == "Horizontal")
                {
                    infractores.Add($"{Path.GetFileName(archivo)} (línea {((IXmlLineInfo)texto).LineNumber})");
                }
            }
        }

        Assert.True(infractores.Count == 0, "TextBlock con MaxWidth dentro de un StackPanel horizontal: " + string.Join(", ", infractores));
    }

    [Fact]
    public void Las_muestras_de_letra_no_cortan_el_nombre_y_lo_reducen_en_un_Viewbox()
    {
        // Las muestras de letra de Crear firma no cortan el nombre con «…»: el nombre va en un Viewbox que solo reduce (#37).
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "CrearFirmaPage.xaml"));
        var muestras = xaml.Descendants()
            .Where(e => e.Name.LocalName == "RadioButton" && (string?)e.Attribute("Style") == "{StaticResource EstiloRadio}")
            .ToList();

        Assert.Equal(3, muestras.Count);
        foreach (var muestra in muestras)
        {
            var nombre = muestra.Descendants().Single(e => e.Name.LocalName == "TextBlock"
                && (string?)e.Attribute("Text") == "{x:Bind ViewModel.Nombre, Mode=OneWay}");
            Assert.Null(nombre.Attribute("TextTrimming"));
            Assert.Contains(nombre.Ancestors(), e => e.Name.LocalName == "Viewbox"
                && (string?)e.Attribute("StretchDirection") == "DownOnly"
                && (string?)e.Attribute("Stretch") == "Uniform");
        }
    }

    [Fact]
    public void Certificate_list_uses_the_equal_row_grid_and_not_UniformGridLayout()
    {
        // UniformGridLayout da a todas las tarjetas el mismo alto: la tarjeta predeterminada, más alta, se recorta (#37).
        // EqualRowGridLayout pone las tarjetas en dos columnas, como en el diseño, y cada fila mide lo que su tarjeta más alta.
        var xaml = XDocument.Load(Path.Combine(CarpetaWinUi(), "Vistas", "CertificadosPage.xaml"));
        Assert.DoesNotContain(xaml.Descendants(), e => e.Name.LocalName == "UniformGridLayout");

        var list = xaml.Descendants().Single(e => e.Name.LocalName == "ItemsRepeater"
            && (string?)e.Attribute(EspacioXaml + "Name") == "Lista");
        var layout = list.Elements().Single(e => e.Name.LocalName == "ItemsRepeater.Layout").Elements().Single();
        Assert.Equal("EqualRowGridLayout", layout.Name.LocalName);
        Assert.Equal("2", (string?)layout.Attribute("Columns"));
    }

    private static bool EsPropia(string clave) => char.IsLower(clave[0]);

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

    [Fact]
    public void Las_fuentes_empaquetadas_con_grosor_en_el_nombre_tienen_reserva_con_la_familia_sin_grosor()
    {
        // Windows 10 agrupa las instancias estáticas de Fraunces bajo la familia «Fraunces», y el nombre con el
        // grosor no resuelve ahí (#80). Por eso cada FontFamily que nombre una fuente incluida con grosor tiene que
        // llevar, en la misma lista, el mismo archivo con el nombre sin grosor como reserva.
        var comprobadas = new List<string>();
        var mal = new List<string>();
        foreach (var archivo in ArchivosXaml())
        {
            foreach (var recurso in XDocument.Load(archivo).Descendants()
                         .Where(e => e.Name.LocalName == "FontFamily" && e.Attribute(EspacioXaml + "Key") is not null))
            {
                var clave = (string)recurso.Attribute(EspacioXaml + "Key")!;
                var entradas = recurso.Value.Split(',')
                    .Select(e => FuenteEmpaquetadaRegex().Match(e.Trim()))
                    .Where(m => m.Success)
                    .Select(m => (Archivo: m.Groups["archivo"].Value, Nombre: m.Groups["nombre"].Value))
                    .ToList();

                foreach (var (archivoFuente, nombre) in entradas)
                {
                    var peso = NombreConGrosorRegex().Match(nombre);
                    if (!peso.Success)
                    {
                        continue;
                    }

                    var familia = peso.Groups["familia"].Value;
                    comprobadas.Add($"{clave}: {archivoFuente}#{nombre}");
                    if (!entradas.Any(e => e.Archivo == archivoFuente && e.Nombre == familia))
                    {
                        mal.Add($"{Path.GetFileName(archivo)} {clave}: falta la reserva {archivoFuente}#{familia}");
                    }
                }
            }
        }

        // Sin esta comprobación la guarda pasaría en vacío si cambiaran los nombres de las fuentes.
        Assert.NotEmpty(comprobadas);
        Assert.Empty(mal);
    }

    private static IEnumerable<string> ArchivosDeLaApp(params string[] extensiones) =>
        Directory.EnumerateFiles(CarpetaWinUi(), "*.*", SearchOption.AllDirectories)
            .Where(f => extensiones.Any(extension => f.EndsWith(extension, StringComparison.Ordinal)))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    private static IEnumerable<string> ArchivosXaml() => ArchivosDeLaApp(".xaml");

    // Temas/ queda fuera de la guarda: ahí están las paletas, es decir, donde se definen los colores, no donde se usan.
    private static IEnumerable<string> FuentesDeLaApp() =>
        ArchivosDeLaApp(".xaml", ".cs")
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Temas{Path.DirectorySeparatorChar}"));

    private static readonly string[] PropiedadesDeColor = ["Background", "Foreground", "Fill", "Stroke", "BorderBrush", "Color"];

    private static bool EsPropiedadDeColor(string nombre) =>
        PropiedadesDeColor.Any(propiedad => nombre == propiedad || nombre.EndsWith(propiedad, StringComparison.Ordinal));

    private static IEnumerable<(int Linea, string Valor)> LiteralesDeColorEnXaml(string xaml)
    {
        // Un color escrito a mano es un valor que no es una extensión de marcado ({ThemeResource…}, {StaticResource…}) ni
        // Transparent, que no es una decisión de color. Cuenta en cuatro sitios:
        //  1. Cualquier atributo, sea cual sea su nombre, cuyo valor entero sea un hex (#RGB, #RGBA, #RRGGBB, #AARRGGBB).
        //  2. Un atributo cuyo nombre es o acaba en Background, Foreground, Fill, Stroke, BorderBrush o Color (TintColor,
        //     PlaceholderForeground…): cualquier valor de los de arriba, sea nombre o hex.
        //  3. El Value de un Setter cuya Property es de color, o cuyo Target acaba en un nombre de color (Raiz.Background).
        //  4. El texto de un elemento hoja: un hex, o cualquier valor si el elemento es un Color de diccionario.
        // Cada literal se devuelve con la línea (base 0) de su elemento, que es donde va la marca de comentario.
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
                var propiedad = (string?)elemento.Attribute("Property") ?? "";
                var destino = ((string?)elemento.Attribute("Target") ?? "").Split('.').Last();
                var valor = (string?)elemento.Attribute("Value") ?? "";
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

    private static bool EsHexCompleto(string valor) => ColorHexadecimalRegex().IsMatch(valor.Trim());

    private static bool EsColorLiteral(string valor)
    {
        var texto = valor.Trim();
        return texto.Length > 0 && !texto.StartsWith('{') && !texto.Equals("Transparent", StringComparison.OrdinalIgnoreCase);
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
        // El bloque de comentario contiguo que termina en la línea de encima. Tiene que ser de líneas enteras de comentario: // seguidas,
        // o un <!-- … --> que empieza en una línea que es solo comentario. Un comentario al final de una línea de código no cuenta.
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

    private static XElement ElementoConNombre(XDocument xaml, string nombre) =>
        xaml.Descendants().Single(e => (string?)e.Attribute(EspacioXaml + "Name") == nombre);

    private static void AfirmarEnPapelClaro(XElement elemento)
    {
        // El elemento está en papel claro: él mismo o un ancestro tiene RequestedTheme="Light". Que ese punto lleve su comentario
        // «Papel real» lo exige la prueba general de En_XAML_RequestedTheme_solo_es_Light_estatico_en_elementos_de_papel.
        Assert.NotNull(elemento.AncestorsAndSelf().FirstOrDefault(e => (string?)e.Attribute("RequestedTheme") == "Light"));
    }

    private static void AfirmarFondoDePapel(XElement imagen)
    {
        // Una apariencia es un PNG transparente: sobre el fondo de la página o de una tarjeta de tema no se lee en Oscuro.
        // Desde la imagen hasta su raíz de papel claro (incluida) tiene que haber un fondo de papel: un token {ThemeResource papel…}
        // o un color literal con «Papel real» justo encima de su elemento.
        var raiz = imagen.AncestorsAndSelf().FirstOrDefault(e => (string?)e.Attribute("RequestedTheme") == "Light");
        Assert.NotNull(raiz);
        var hayFondoDePapel = false;
        foreach (var elemento in imagen.AncestorsAndSelf())
        {
            var fondo = (string?)elemento.Attribute("Background");
            if (fondo is not null && fondo.StartsWith("{ThemeResource papel", StringComparison.Ordinal))
            {
                hayFondoDePapel = true;
            }
            else if (fondo is not null && EsColorLiteral(fondo)
                && elemento.PreviousNode is XComment comentario && comentario.Value.Trim().StartsWith("Papel real", StringComparison.Ordinal))
            {
                hayFondoDePapel = true;
            }

            if (hayFondoDePapel || elemento == raiz)
            {
                break;
            }
        }

        Assert.True(hayFondoDePapel, $"{imagen.Name.LocalName}: la apariencia transparente no tiene fondo de papel (un {{ThemeResource papel…}} o un color «Papel real») hasta su raíz de papel claro.");
    }

    private static IEnumerable<string> CodigoDeLaApp() => ArchivosDeLaApp(".cs");

    [GeneratedRegex(@"\{(?:ThemeResource|StaticResource)\s+(?<clave>[^\s}]+)\s*\}")]
    private static partial Regex ReferenciaRegex();

    [GeneratedRegex(@"#(?:[0-9A-Fa-f]{8}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{3})\b|Color\.FromArgb\(|ColorHelper\.FromArgb\(|\bColors\.(?!Transparent\b)[A-Z]\w*|new\s+(?:Windows\.UI\.|Microsoft\.UI\.)?Color\s*\{")]
    private static partial Regex ColorEscritoAManoCodigoRegex();

    [GeneratedRegex(@"^#(?:[0-9A-Fa-f]{3,4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$")]
    private static partial Regex ColorHexadecimalRegex();

    [GeneratedRegex(@"papel real|color fijo:", RegexOptions.IgnoreCase)]
    private static partial Regex MarcaDeColorRegex();

    [GeneratedRegex(@"^ms-appx:///Assets/Fuentes/(?<archivo>[^#]+)#(?<nombre>.+)$")]
    private static partial Regex FuenteEmpaquetadaRegex();

    [GeneratedRegex(@"^(?<familia>.+?)\s+(?:Thin|ExtraLight|Light|Medium|SemiBold|Bold|ExtraBold|Black)$")]
    private static partial Regex NombreConGrosorRegex();

    [GeneratedRegex(@"(?<atributo>Padding|Margin|BorderThickness)=""\{(?:ThemeResource|StaticResource)\s+(?<clave>[^\s}]+)\s*\}""")]
    private static partial Regex ThicknessRegex();
}
