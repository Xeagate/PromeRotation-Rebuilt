using System;

namespace Glasswork.Charts;

/// <summary>
/// Nice value axes: ranges widened to whole steps of 1, 2, 2.5 or 5 times a power of ten, with about as many ticks as
/// the plot has room for. Pure arithmetic in double precision, so axes over large or tiny values keep exact ticks.
/// </summary>
public static class ChartTicks
{
    /// <summary>The fewest ticks an axis aims for: its two ends.</summary>
    public const int MinimumTargetCount = 2;

    /// <summary>The most ticks an axis aims for, however tall the plot.</summary>
    public const int MaximumTargetCount = 10;

    /// <summary>The label lines between two ticks a plot aims for, so labels never crowd: a gridline every two and a half lines of label text.</summary>
    public const float LinesPerTick = 2.5f;

    // A flat series is padded by a tenth of its value on each side so its line sits inside the plot rather than on an edge.
    private const double FlatPadding = 0.1;
    private const double StepTolerance = 1e-6;
    private const double OneStep = 1.0;
    private const double TwoSteps = 2.0;
    private const double TwoAndAHalfSteps = 2.5;
    private const double FiveSteps = 5.0;
    private const double TenSteps = 10.0;

    /// <summary>
    /// The smallest nice step at or above <paramref name="roughStep"/>: 1, 2, 2.5 or 5 times a power of ten. A step
    /// that is not a positive finite number gives 1.
    /// </summary>
    public static float NiceStep(float roughStep)
    {
        if (!(roughStep > 0f) || !float.IsFinite(roughStep))
        {
            return 1f;
        }

        return (float)RoundUpToNice(roughStep);
    }

    /// <summary>
    /// The range from <paramref name="minimum"/> to <paramref name="maximum"/> widened to whole multiples of a nice step
    /// chosen for about <paramref name="targetCount"/> ticks (clamped to <see cref="MinimumTargetCount"/> and
    /// <see cref="MaximumTargetCount"/>). Reversed bounds are swapped; a flat range is padded around its value; a bound
    /// that is not finite reads as the unit range.
    /// </summary>
    public static ChartRange Nice(float minimum, float maximum, int targetCount) =>
        Fit(minimum, maximum, false, null, null, targetCount);

    /// <summary>
    /// The value axis for data spanning <paramref name="dataMinimum"/> to <paramref name="dataMaximum"/>: zero joins the
    /// range when <paramref name="includeZero"/> is set (bars and areas rise from it), a given <paramref name="minimum"/>
    /// or <paramref name="maximum"/> replaces that end exactly, and every end not given is widened to a whole step. No
    /// data (either data bound not finite) fits the unit range from 0 to 1; a flat range is padded by a tenth of its
    /// value on each side that is free to move, or to 1 when the value is 0.
    /// </summary>
    public static ChartRange Fit(float dataMinimum, float dataMaximum, bool includeZero, float? minimum, float? maximum, int targetCount)
    {
        var hasData = float.IsFinite(dataMinimum) && float.IsFinite(dataMaximum);
        var low = hasData ? Math.Min(dataMinimum, dataMaximum) : 0.0;
        var high = hasData ? Math.Max(dataMinimum, dataMaximum) : 1.0;
        if (includeZero)
        {
            low = Math.Min(low, 0.0);
            high = Math.Max(high, 0.0);
        }

        var fixedLow = minimum.HasValue && float.IsFinite(minimum.Value);
        var fixedHigh = maximum.HasValue && float.IsFinite(maximum.Value);
        low = fixedLow ? minimum!.Value : low;
        high = fixedHigh ? maximum!.Value : high;
        OrderBounds(ref low, ref high, fixedLow, fixedHigh);
        if (high - low <= 0.0)
        {
            Unflatten(ref low, ref high, fixedLow, fixedHigh, includeZero);
        }

        var target = Math.Clamp(targetCount, MinimumTargetCount, MaximumTargetCount);
        var step = high > low ? RoundUpToNice((high - low) / (target - 1)) : OneStep;
        var bottom = fixedLow ? low : Math.Floor(low / step + StepTolerance) * step;
        var top = fixedHigh ? high : Math.Ceiling(high / step - StepTolerance) * step;
        return new ChartRange((float)bottom + 0f, (float)top + 0f, (float)step);
    }

    /// <summary>
    /// The tick count a plot <paramref name="plotHeight"/> pixels tall aims for when its labels are
    /// <paramref name="lineHeight"/> pixels tall: one tick every <see cref="LinesPerTick"/> lines plus the bottom one,
    /// clamped to <see cref="MinimumTargetCount"/> and <see cref="MaximumTargetCount"/>.
    /// </summary>
    public static int TargetCount(float plotHeight, float lineHeight)
    {
        if (!(lineHeight > 0f) || !(plotHeight > 0f) || !float.IsFinite(plotHeight))
        {
            return MinimumTargetCount;
        }

        var intervals = (int)MathF.Min(plotHeight / (lineHeight * LinesPerTick), MaximumTargetCount);
        return Math.Clamp(intervals + 1, MinimumTargetCount, MaximumTargetCount);
    }

    private static double RoundUpToNice(double roughStep)
    {
        var power = Math.Pow(10.0, Math.Floor(Math.Log10(roughStep)));
        var fraction = roughStep / power;
        if (fraction <= OneStep + StepTolerance)
        {
            return OneStep * power;
        }

        if (fraction <= TwoSteps + StepTolerance)
        {
            return TwoSteps * power;
        }

        if (fraction <= TwoAndAHalfSteps + StepTolerance)
        {
            return TwoAndAHalfSteps * power;
        }

        return fraction <= FiveSteps + StepTolerance ? FiveSteps * power : TenSteps * power;
    }

    // A fixed bound wins over the data: data entirely past a fixed end collapses the free end onto it, and the flat
    // range then opens away from the fixed end. Two fixed bounds given the wrong way round are swapped.
    private static void OrderBounds(ref double low, ref double high, bool fixedLow, bool fixedHigh)
    {
        if (low <= high)
        {
            return;
        }

        if (fixedLow == fixedHigh)
        {
            (low, high) = (high, low);
            return;
        }

        if (fixedLow)
        {
            high = low;
            return;
        }

        low = high;
    }

    private static void Unflatten(ref double low, ref double high, bool fixedLow, bool fixedHigh, bool includeZero)
    {
        if (fixedLow && fixedHigh)
        {
            return;
        }

        var value = low;
        var padding = value == 0.0 ? OneStep : Math.Abs(value) * FlatPadding;
        var lowerFree = !fixedLow && !(includeZero && value == 0.0 && !fixedHigh);
        var upperFree = !fixedHigh;
        if (upperFree)
        {
            high = value + padding;
        }

        if (lowerFree && (value != 0.0 || !upperFree))
        {
            low = value - padding;
        }
    }
}
