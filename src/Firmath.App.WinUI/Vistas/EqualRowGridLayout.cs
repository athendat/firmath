// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Windows.Foundation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Rejilla de columnas iguales para un <see cref="ItemsRepeater"/>, como <c>grid-template-columns: repeat(n, 1fr)</c>: cada
/// fila mide lo que su elemento más alto y los de la fila se estiran a esa altura. A diferencia de
/// <see cref="UniformGridLayout"/>, no impone un alto común a todas las tarjetas, así que ninguna se recorta (#37).
/// Si no caben las columnas con su ancho mínimo, se apilan en una sola.
/// </summary>
public sealed partial class EqualRowGridLayout : NonVirtualizingLayout
{
    /// <summary>Cuántas columnas como máximo.</summary>
    public int Columns { get; set; } = 2;

    /// <summary>El ancho por debajo del cual una columna no cabe y la rejilla pasa a menos columnas.</summary>
    public double MinColumnWidth { get; set; } = 320;

    /// <summary>Separación horizontal entre columnas.</summary>
    public double ColumnSpacing { get; set; } = 16;

    /// <summary>Separación vertical entre filas.</summary>
    public double RowSpacing { get; set; } = 16;

    protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
    {
        ArgumentNullException.ThrowIfNull(context);
        var (columns, columnWidth) = FitColumns(availableSize.Width);
        foreach (var child in context.Children)
        {
            child.Measure(new Size(columnWidth, double.PositiveInfinity));
        }

        var height = RowHeights(context.Children, columns).Sum();
        var rows = (context.Children.Count + columns - 1) / columns;
        height += Math.Max(0, rows - 1) * RowSpacing;
        var width = double.IsInfinity(availableSize.Width) ? (columnWidth * columns) + ((columns - 1) * ColumnSpacing) : availableSize.Width;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
    {
        ArgumentNullException.ThrowIfNull(context);
        var (columns, columnWidth) = FitColumns(finalSize.Width);
        var rowHeights = RowHeights(context.Children, columns);
        var y = 0.0;
        for (var i = 0; i < context.Children.Count; i++)
        {
            var row = i / columns;
            var column = i % columns;
            if (column == 0 && row > 0)
            {
                y += rowHeights[row - 1] + RowSpacing;
            }

            var x = column * (columnWidth + ColumnSpacing);
            context.Children[i].Arrange(new Rect(x, y, columnWidth, rowHeights[row]));
        }

        return finalSize;
    }

    // Cuántas columnas caben con su ancho mínimo y qué ancho le toca a cada una.
    private (int Columns, double Width) FitColumns(double available)
    {
        if (double.IsInfinity(available) || available <= 0)
        {
            return (Columns, MinColumnWidth);
        }

        var columns = Math.Max(1, Columns);
        while (columns > 1 && (columns * MinColumnWidth) + ((columns - 1) * ColumnSpacing) > available)
        {
            columns--;
        }

        return (columns, Math.Max(0, (available - ((columns - 1) * ColumnSpacing)) / columns));
    }

    // El alto de cada fila: el del elemento más alto de la fila, ya medido.
    private static double[] RowHeights(IReadOnlyList<UIElement> children, int columns)
    {
        var rows = new double[(children.Count + columns - 1) / columns];
        for (var i = 0; i < children.Count; i++)
        {
            rows[i / columns] = Math.Max(rows[i / columns], children[i].DesiredSize.Height);
        }

        return rows;
    }
}
