// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Ticket 22: guardas baratas sobre los textos de la interfaz. No sustituyen la revisión contra los diseños
/// (que es manual), solo impiden que se cuele un texto vacío, una palabra técnica fuera de «Detalles técnicos»
/// o un error en una ventana emergente.
/// </summary>
public sealed partial class RevisionDeTextosTests
{
    /// <summary>Los únicos textos que pueden usar vocabulario técnico: los de «Detalles técnicos» de Verificar.</summary>
    private static readonly HashSet<string> ClavesDeDetallesTecnicos =
    [
        "Verificar_DetalleHash",
        "Verificar_DetalleEmisor",
        "Verificar_NivelPkcs7",
    ];

    [GeneratedRegex(@"\bhash\b|llave privada|clave privada|PKCS|PAdES|\bCN\b|OCSP|\bCRL\b|SHA-?\d+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PalabrasTecnicas();

    /// <summary>Autoridades cubanas cuya cadena no está comprobada: solo pueden mencionarse como «pendiente de comprobar».</summary>
    [GeneratedRegex(@"Softel|Tecnomática|Segurmática|DATYS", RegexOptions.CultureInvariant)]
    private static partial Regex AutoridadesSinComprobar();

    private static Dictionary<string, string> TodosLosTextos()
    {
        var conjunto = Textos.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)
            ?? throw new InvalidOperationException("No se pudo leer Textos.resx.");
        var textos = new Dictionary<string, string>();
        foreach (DictionaryEntry entrada in conjunto)
        {
            textos[(string)entrada.Key] = (string)entrada.Value!;
        }

        return textos;
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Firmath.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró Firmath.slnx.");
    }

    private static IEnumerable<string> ArchivosDeLasApps(params string[] extensiones)
    {
        var src = Path.Combine(RaizDelRepositorio(), "src");
        return Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories)
            .Where(f => extensiones.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));
    }

    [Fact]
    public void Ningun_texto_de_la_interfaz_esta_vacio()
    {
        // Los que son solo un espacio o un signo (« de ATHENDAT», «.») tienen contenido; los vacíos de verdad no.
        var vacios = TodosLosTextos().Where(t => t.Value.Length == 0).Select(t => t.Key).ToList();

        // MovilFirma_AvisoFin es el cierre vacío del aviso móvil: «Ya tiene 1 firma válida de X» no lleva punto.
        Assert.Equal(["MovilFirma_AvisoFin"], vacios);
    }

    [Fact]
    public void Las_palabras_tecnicas_solo_aparecen_en_Detalles_tecnicos()
    {
        var intrusos = TodosLosTextos()
            .Where(t => !ClavesDeDetallesTecnicos.Contains(t.Key) && PalabrasTecnicas().IsMatch(t.Value))
            .Select(t => $"{t.Key}: {t.Value}")
            .ToList();

        Assert.Empty(intrusos);
    }

    [Fact]
    public void Ninguna_autoridad_sin_comprobar_aparece_como_compatible()
    {
        // XETID es la única autoridad comprobada. Las demás solo pueden aparecer como «pendiente de comprobar».
        var intrusos = TodosLosTextos()
            .Where(t => AutoridadesSinComprobar().IsMatch(t.Value)
                        && !t.Value.Contains("pendiente de comprobar", StringComparison.OrdinalIgnoreCase))
            .Select(t => $"{t.Key}: {t.Value}")
            .ToList();

        Assert.Empty(intrusos);
    }

    [Fact]
    public void Los_textos_de_Detalles_tecnicos_existen()
    {
        var textos = TodosLosTextos();

        Assert.All(ClavesDeDetallesTecnicos, clave => Assert.Contains(clave, textos.Keys));
    }

    [Fact]
    public void Toda_clave_citada_en_el_codigo_o_en_el_XAML_existe_en_Textos()
    {
        var claves = TodosLosTextos().Keys.ToHashSet();
        var citas = new Regex(@"\bTextos\.([A-Za-z0-9]+_[A-Za-z0-9_]+)\b");
        var inexistentes = ArchivosDeLasApps(".cs", ".xaml")
            .SelectMany(f => citas.Matches(File.ReadAllText(f)).Select(m => (f, clave: m.Groups[1].Value)))
            .Where(c => !claves.Contains(c.clave))
            .Select(c => $"{Path.GetFileName(c.f)}: {c.clave}")
            .ToList();

        Assert.Empty(inexistentes);
    }

    [Fact]
    public void Ningun_error_se_muestra_en_una_ventana_emergente()
    {
        var emergentes = new Regex(@"ContentDialog|MessageDialog|MessageBox|DisplayAlert|DisplayPromptAsync|Snackbar|Toast|TeachingTip|AppNotification");
        var encontrados = ArchivosDeLasApps(".cs", ".xaml")
            .Where(f => emergentes.IsMatch(File.ReadAllText(f)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(encontrados);
    }

    [Fact]
    public void La_unica_hoja_de_opciones_es_la_de_elegir_camara_o_galeria()
    {
        // DisplayActionSheet no es un error: es el selector de «Fotografiar» o «Elegir de la galería».
        var hojas = ArchivosDeLasApps(".cs", ".xaml")
            .Where(f => File.ReadAllText(f).Contains("DisplayActionSheet", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(["CrearFirmaPage.xaml.cs"], hojas);
    }

    [Fact]
    public void La_vista_previa_de_Crear_firma_en_el_telefono_usa_el_nombre_escrito_y_no_uno_fijo()
    {
        var xaml = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.Maui", "Vistas", "CrearFirmaPage.xaml"));

        Assert.DoesNotContain("Text=\"María\"", xaml, StringComparison.Ordinal);
    }
}
