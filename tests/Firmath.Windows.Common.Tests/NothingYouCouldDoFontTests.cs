// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Windows;
using System.Windows.Media;

namespace Firmath.Windows.Common.Tests;

/// <summary>
/// Mide el propio archivo de la fuente Nothing You Could Do, no la app: cada tilde del español tiene que quedar
/// clara por encima de su letra, inclinada como la escritura, y ningún acento puede superar la línea del ascender.
/// Si el acento toca la letra o casi, a tamaño de firma se lee como si faltara (#93). Las dos copias del TTF, la de
/// WinUI y la de MAUI, se miden con la misma regla.
/// </summary>
public sealed class NothingYouCouldDoFontTests
{
    // Separación mínima entre la letra y el acento, en em. Las minúsculas llevan el acento escalado x1,3 y las
    // mayúsculas el tamaño original, porque con más tamaño no cabrían bajo el ascender (decisión del dueño, #93).
    private const double MinimumGapLowercaseInEm = 0.05;
    private const double MinimumGapCapitalInEm = 0.025;

    // hhea.ascent (igual que OS/2 winAscent) de la fuente: 959 unidades sobre 1024 por em.
    private const double AscenderInEm = 959.0 / 1024.0;

    // Medimos con 1 em = 1000 unidades de render para tener precisión de sobra antes de pasar a em.
    private const double MeasureEmSize = 1000;

    // WPF aplana cada curva desde un punto de inicio que depende del glifo, así que las cajas de los trazos
    // no coinciden al milímetro: la tolerancia cubre ese redondeo (3 de 1000 unidades por em).
    private const double FigureSizeTolerance = 3;

    private static readonly (char Base, char Accented)[] SpanishAccentPairs =
    [
        ('a', 'á'), ('e', 'é'), ('i', 'í'), ('o', 'ó'), ('u', 'ú'),
        ('A', 'Á'), ('E', 'É'), ('I', 'Í'), ('O', 'Ó'), ('U', 'Ú'),
        ('n', 'ñ'), ('N', 'Ñ'), ('u', 'ü'), ('U', 'Ü'),
    ];

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "src", "Firmath.App.WinUI")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir.FullName;
    }

    private static List<List<Point>> Figures(Geometry geometry)
    {
        var figures = new List<List<Point>>();
        foreach (var figure in geometry.GetFlattenedPathGeometry().Figures)
        {
            var points = new List<Point> { figure.StartPoint };
            foreach (var segment in figure.Segments.OfType<PolyLineSegment>())
            {
                points.AddRange(segment.Points);
            }

            figures.Add(points);
        }

        return figures;
    }

    private static List<Point> Points(Geometry geometry) => Figures(geometry).SelectMany(f => f).ToList();

    // Dos trazos tienen la misma forma si miden lo mismo, sin mirar dónde están: al componer el glifo acentuado,
    // WPF puede desplazar el trazo de la letra unas unidades, y eso no cambia su tamaño.
    private static bool SameSize(List<Point> a, List<Point> b) =>
        Math.Abs((a.Max(p => p.X) - a.Min(p => p.X)) - (b.Max(p => p.X) - b.Min(p => p.X))) < FigureSizeTolerance
        && Math.Abs((a.Max(p => p.Y) - a.Min(p => p.Y)) - (b.Max(p => p.Y) - b.Min(p => p.Y))) < FigureSizeTolerance;

    /// <summary>
    /// Separa el glifo acentuado en los trazos de la letra y los del acento. Los trazos de la letra son los que tienen la
    /// forma de un trazo de la letra base: en la í el punto de la i se sustituye por la tilde, así que la tinta de la letra
    /// es solo el tallo. Devuelve null si ningún trazo del acento queda entero por encima de la letra.
    /// </summary>
    private static (List<Point> Letter, List<Point> Accent)? SplitLetterAndAccent(GlyphTypeface font, char baseChar, char accentedChar)
    {
        var baseFigures = Figures(font.GetGlyphOutline(font.CharacterToGlyphMap[baseChar], MeasureEmSize, MeasureEmSize));
        var accentedFigures = Figures(font.GetGlyphOutline(font.CharacterToGlyphMap[accentedChar], MeasureEmSize, MeasureEmSize));

        var letterFigures = accentedFigures
            .Where(figure => baseFigures.Any(baseFigure => SameSize(figure, baseFigure)))
            .ToList();
        if (letterFigures.Count == 0)
        {
            return null;
        }

        // En WPF el eje Y crece hacia abajo: "arriba" es un Y menor.
        var letterTop = letterFigures.SelectMany(f => f).Min(p => p.Y);

        var accentFigures = accentedFigures
            .Where(figure => !letterFigures.Contains(figure) && figure.All(p => p.Y < letterTop))
            .ToList();
        if (accentFigures.Count == 0)
        {
            return null;
        }

        return (letterFigures.SelectMany(f => f).ToList(), accentFigures.SelectMany(f => f).ToList());
    }

    /// <summary>Centro horizontal de la tinta de un conjunto de puntos, en em.</summary>
    private static double CenterXInEm(List<Point> points) =>
        (points.Min(p => p.X) + points.Max(p => p.X)) / 2 / MeasureEmSize;

    /// <summary>Altura del punto más alto del glifo, en em por encima de la línea base.</summary>
    private static double InkTopInEm(GlyphTypeface font, char c)
    {
        var outline = font.GetGlyphOutline(font.CharacterToGlyphMap[c], MeasureEmSize, MeasureEmSize);
        return -Points(outline).Min(p => p.Y) / MeasureEmSize;
    }

    [Theory]
    [InlineData("src/Firmath.App.WinUI/Assets/Fuentes/NothingYouCouldDo.ttf")]
    [InlineData("src/Firmath.App.Maui/Resources/Fonts/NothingYouCouldDo.ttf")]
    public void Every_spanish_accent_sits_clearly_above_its_letter(string relativePath)
    {
        var font = new GlyphTypeface(new Uri(Path.Combine(RepositoryRoot(), relativePath)));

        var problems = new List<string>();
        foreach (var (baseChar, accentedChar) in SpanishAccentPairs)
        {
            var parts = SplitLetterAndAccent(font, baseChar, accentedChar);
            if (parts is null)
            {
                problems.Add($"{accentedChar}: no accent figure lies entirely above '{baseChar}'");
                continue;
            }

            var (letter, accent) = parts.Value;
            var minimumGap = char.IsUpper(baseChar) ? MinimumGapCapitalInEm : MinimumGapLowercaseInEm;
            var gap = (letter.Min(p => p.Y) - accent.Max(p => p.Y)) / MeasureEmSize;
            if (gap < minimumGap)
            {
                problems.Add($"{accentedChar}: gap {gap:0.000} em over '{baseChar}' is below {minimumGap:0.000} em");
            }

            // La escritura se inclina a la derecha: el acento, que está arriba, tiene que quedar a la derecha del centro
            // de la letra. Centrado a secas, la é de «Pérez» choca con la P.
            var lean = CenterXInEm(accent) - CenterXInEm(letter);
            if (lean <= 0)
            {
                problems.Add($"{accentedChar}: accent centre is not right of the centre of '{baseChar}' (lean {lean:0.000} em)");
            }

            var top = InkTopInEm(font, accentedChar);
            if (top > AscenderInEm)
            {
                problems.Add($"{accentedChar}: ink top {top:0.000} em is above the ascender {AscenderInEm:0.000} em");
            }
        }

        Assert.Empty(problems);
    }

    [Fact]
    public void Both_font_copies_are_the_same_file()
    {
        // Las dos copias se reemplazan a la vez: si solo cambia una, la app de Windows y la de Android no se ven igual.
        var root = RepositoryRoot();
        var winUi = File.ReadAllBytes(Path.Combine(root, "src/Firmath.App.WinUI/Assets/Fuentes/NothingYouCouldDo.ttf"));
        var maui = File.ReadAllBytes(Path.Combine(root, "src/Firmath.App.Maui/Resources/Fonts/NothingYouCouldDo.ttf"));

        Assert.Equal(winUi, maui);
    }
}
