using System;

namespace Glasswork.Charts;

/// <summary>
/// What a chart reads from its data before it draws: how many categories it has and the span its finite values cover.
/// NaN and the infinities are gaps everywhere: skipped, never drawn and never part of an extent.
/// </summary>
public static class ChartData
{
    /// <summary>The number of categories: the length of the longest series.</summary>
    public static int CategoryCount(ReadOnlySpan<ChartSeries> series)
    {
        var count = 0;
        for (var index = 0; index < series.Length; index++)
        {
            count = Math.Max(count, series[index].Values.Length);
        }

        return count;
    }

    /// <summary>The value at <paramref name="index"/>, or NaN past the end, so a short series reads as a gap.</summary>
    public static float ValueAt(ReadOnlySpan<float> values, int index) =>
        (uint)index < (uint)values.Length ? values[index] : float.NaN;

    /// <summary>The smallest and largest finite values; false, with both NaN, when there is none.</summary>
    public static bool Extent(ReadOnlySpan<float> values, out float minimum, out float maximum)
    {
        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        for (var index = 0; index < values.Length; index++)
        {
            var value = values[index];
            if (!float.IsFinite(value))
            {
                continue;
            }

            minimum = MathF.Min(minimum, value);
            maximum = MathF.Max(maximum, value);
        }

        return Settle(ref minimum, ref maximum);
    }

    /// <summary>
    /// The smallest and largest finite values over every series; false, with both NaN, when there is none. Stacked,
    /// each category's positive values sum upward and its negative values downward, and the extent covers those sums.
    /// </summary>
    public static bool Extent(ReadOnlySpan<ChartSeries> series, bool stacked, out float minimum, out float maximum)
    {
        if (stacked)
        {
            return StackedExtent(series, out minimum, out maximum);
        }

        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        for (var seriesIndex = 0; seriesIndex < series.Length; seriesIndex++)
        {
            if (!Extent(series[seriesIndex].Values.Span, out var low, out var high))
            {
                continue;
            }

            minimum = MathF.Min(minimum, low);
            maximum = MathF.Max(maximum, high);
        }

        return Settle(ref minimum, ref maximum);
    }

    private static bool StackedExtent(ReadOnlySpan<ChartSeries> series, out float minimum, out float maximum)
    {
        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        var categories = CategoryCount(series);
        for (var category = 0; category < categories; category++)
        {
            var above = 0f;
            var below = 0f;
            var any = false;
            for (var seriesIndex = 0; seriesIndex < series.Length; seriesIndex++)
            {
                var value = ValueAt(series[seriesIndex].Values.Span, category);
                if (!float.IsFinite(value))
                {
                    continue;
                }

                any = true;
                if (value >= 0f)
                {
                    above += value;
                    continue;
                }

                below += value;
            }

            if (!any)
            {
                continue;
            }

            minimum = MathF.Min(minimum, below);
            maximum = MathF.Max(maximum, above);
        }

        return Settle(ref minimum, ref maximum);
    }

    private static bool Settle(ref float minimum, ref float maximum)
    {
        if (minimum <= maximum && float.IsFinite(minimum) && float.IsFinite(maximum))
        {
            return true;
        }

        minimum = float.NaN;
        maximum = float.NaN;
        return false;
    }
}
