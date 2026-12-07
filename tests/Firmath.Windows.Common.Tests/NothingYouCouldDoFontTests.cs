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
    // Medidas de la fuente, en unidades (1024 por em), tal como las fija tools/fonts/fix_nothing_you_could_do_accents.py.
    private const double UnitsPerEm = 1024;
    private const double LowercaseGapUnits = 62; // 0,06 em por encima de la letra (acento de minúscula, escalado x1,3)
    private const double CapitalGapUnits = 31; // 0,03 em por encima de la letra (acento de mayúscula, tamaño original)
    // Las separaciones se miden sobre la tinta real de la letra, no sobre su caja: en las mayúsculas la tinta queda algo
    // más baja que la caja (los puntos de control de la caja la inflan), así que el mínimo se cumple con margen.
    private const double AscenderUnits = 959; // hhea.ascent, igual que OS/2 winAscent: ningún acento lo supera

    // WPF redondea al aplanar las curvas: la tolerancia de medio punto absorbe ese redondeo y nada más.
    private const double GapToleranceUnits = 0.5;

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
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src", "Firmath.App.WinUI")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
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

    private static List<Point> Points(Geometry geometry) => Figures(geometry).SelectMany(figure => figure).ToList();

    // Dos trazos tienen la misma forma si miden lo mismo, sin mirar dónde están: al componer el glifo acentuado,
    // WPF puede desplazar el trazo de la letra unas unidades, y eso no cambia su tamaño.
    private static bool SameSize(List<Point> first, List<Point> second) =>
        Math.Abs((first.Max(point => point.X) - first.Min(point => point.X)) - (second.Max(point => point.X) - second.Min(point => point.X))) < FigureSizeTolerance
        && Math.Abs((first.Max(point => point.Y) - first.Min(point => point.Y)) - (second.Max(point => point.Y) - second.Min(point => point.Y))) < FigureSizeTolerance;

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
        var letterTop = letterFigures.SelectMany(figure => figure).Min(point => point.Y);

        var accentFigures = accentedFigures
            .Where(figure => !letterFigures.Contains(figure) && figure.All(point => point.Y < letterTop))
            .ToList();
        if (accentFigures.Count == 0)
        {
            return null;
        }

        return (letterFigures.SelectMany(figure => figure).ToList(), accentFigures.SelectMany(figure => figure).ToList());
    }

    /// <summary>Centro horizontal de la tinta de un conjunto de puntos, en em.</summary>
    private static double CenterXInEm(List<Point> points) =>
        (points.Min(point => point.X) + points.Max(point => point.X)) / 2 / MeasureEmSize;

    /// <summary>Altura del punto más alto del glifo, en unidades por encima de la línea base.</summary>
    private static double InkTopInUnits(GlyphTypeface font, char character)
    {
        var outline = font.GetGlyphOutline(font.CharacterToGlyphMap[character], MeasureEmSize, MeasureEmSize);
        return -Points(outline).Min(point => point.Y) / MeasureEmSize * UnitsPerEm;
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
            var requiredGapUnits = char.IsUpper(baseChar) ? CapitalGapUnits : LowercaseGapUnits;
            var gapUnits = (letter.Min(point => point.Y) - accent.Max(point => point.Y)) / MeasureEmSize * UnitsPerEm;
            if (gapUnits < requiredGapUnits - GapToleranceUnits)
            {
                problems.Add($"{accentedChar}: gap {gapUnits:0.0} units over '{baseChar}' is below {requiredGapUnits} units");
            }

            // La escritura se inclina a la derecha: el acento, que está arriba, tiene que quedar a la derecha del centro
            // de la letra. Centrado a secas, la é de «Pérez» choca con la P.
            var lean = CenterXInEm(accent) - CenterXInEm(letter);
            if (lean <= 0)
            {
                problems.Add($"{accentedChar}: accent centre is not right of the centre of '{baseChar}' (lean {lean:0.000} em)");
            }

            var topUnits = InkTopInUnits(font, accentedChar);
            if (topUnits > AscenderUnits)
            {
                problems.Add($"{accentedChar}: ink top {topUnits:0.0} units is above the ascender {AscenderUnits} units");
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
