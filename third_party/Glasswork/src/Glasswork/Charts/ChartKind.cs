namespace Glasswork.Charts;

/// <summary>How a chart draws its series over the categories.</summary>
public enum ChartKind
{
    /// <summary>Each series as a line through its values, one point per category.</summary>
    Line = 0,

    /// <summary>Each series as a line with a soft gradient fill down to the baseline.</summary>
    Area = 1,

    /// <summary>One bar per series in each category, side by side, rising from zero.</summary>
    Bar = 2,

    /// <summary>One bar per category with the series stacked on each other, positives upward and negatives downward from zero.</summary>
    StackedBar = 3,
}
