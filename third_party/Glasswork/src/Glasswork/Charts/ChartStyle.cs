using System;

namespace Glasswork.Charts;

/// <summary>
/// How a chart lays itself out. <c>default</c> is the usual chart: the Look's default height, value labels and
/// category labels, gridlines, a legend for more than one series, the hover guide and card, a value axis fitted to the
/// data and values formatted as <see cref="ChartFormat.DefaultFormat"/>. The switches are properties whose default is
/// on, so <c>new ChartStyle { Legend = false }</c> turns off only the legend.
/// </summary>
public struct ChartStyle
{
    /// <summary>The chart's height in logical units, labels and legend included; 0 takes the Look's row height four times over.</summary>
    public float Height;

    /// <summary>The bottom of the value axis; null fits the data, with zero included for bars and areas.</summary>
    public float? Minimum;

    /// <summary>The top of the value axis; null fits the data, with zero included for bars and areas.</summary>
    public float? Maximum;

    /// <summary>The label of each category, shown under the plot and as the hover card's title; optional.</summary>
    public ReadOnlyMemory<string> Categories;

    /// <summary>A .NET numeric format for the value labels and the hover card ("0", "0.0", "0%"); empty takes <see cref="ChartFormat.DefaultFormat"/>.</summary>
    public ReadOnlyMemory<char> ValueFormat;

    private bool hideAxes;
    private bool hideGrid;
    private bool hideLegend;
    private bool hideHover;

    /// <summary>Value labels on the leading edge and category labels under the plot; on by default.</summary>
    public bool Axes
    {
        readonly get => !hideAxes;
        set => hideAxes = !value;
    }

    /// <summary>A horizontal gridline at every value label; on by default.</summary>
    public bool Grid
    {
        readonly get => !hideGrid;
        set => hideGrid = !value;
    }

    /// <summary>The series' labels under the plot when there is more than one series; on by default.</summary>
    public bool Legend
    {
        readonly get => !hideLegend;
        set => hideLegend = !value;
    }

    /// <summary>A guide at the category under the pointer and a card with each series' value there; on by default.</summary>
    public bool Hover
    {
        readonly get => !hideHover;
        set => hideHover = !value;
    }
}
