using System;
using System.Numerics;

namespace Glasswork.Charts;

/// <summary>
/// Where a chart's data lands in pixels: the plot inside its labels, the x of each category for lines and the band of
/// each category for bars, the bars inside a band, the runs of finite values a line connects, the stride that keeps
/// category labels apart, and a donut's segment angles with gaps between them. Angles are in radians, measured
/// clockwise on screen from the positive x axis, as ImGui's arcs take them.
/// </summary>
public static class ChartGeometry
{
    /// <summary>The share of its band a bar group fills; the rest is the gap between categories.</summary>
    public const float BarFill = 0.7f;

    /// <summary>A full turn in radians.</summary>
    public const float FullTurn = MathF.PI * 2f;

    /// <summary>The angle a donut's first segment starts at: straight up.</summary>
    public const float TopAngle = -MathF.PI * 0.5f;

    /// <summary>
    /// The plot inside <paramref name="bounds"/> after the value labels take <paramref name="leading"/> pixels on the
    /// left, <paramref name="top"/> pixels stay free above, and the category labels and the legend take
    /// <paramref name="bottom"/> pixels below; never narrower or shorter than nothing.
    /// </summary>
    public static Rect Plot(Rect bounds, float leading, float top, float bottom)
    {
        var left = MathF.Min(bounds.X + MathF.Max(leading, 0f), bounds.Max.X);
        var upper = MathF.Min(bounds.Y + MathF.Max(top, 0f), bounds.Max.Y);
        var lower = MathF.Max(bounds.Max.Y - MathF.Max(bottom, 0f), upper);
        return new Rect(new Vector2(left, upper), new Vector2(bounds.Max.X, lower));
    }

    /// <summary>The x of a line's point for category <paramref name="index"/> of <paramref name="count"/>: the first on the left edge, the last on the right, one alone in the middle.</summary>
    public static float PointX(float left, float width, int index, int count) =>
        count <= 1 ? left + width * 0.5f : left + width * index / (count - 1);

    /// <summary>The centre of category <paramref name="index"/>'s band when <paramref name="count"/> bands share <paramref name="width"/> equally.</summary>
    public static float BandCenter(float left, float width, int index, int count) =>
        count <= 0 ? left + width * 0.5f : left + width * (index + 0.5f) / count;

    /// <summary>
    /// The width of one bar when <paramref name="seriesCount"/> bars stand side by side, <paramref name="gap"/> pixels
    /// apart, in each of <paramref name="categoryCount"/> bands across <paramref name="width"/>: the group fills
    /// <see cref="BarFill"/> of its band, and no bar is wider than <paramref name="maximum"/> or narrower than one pixel.
    /// </summary>
    public static float BarWidth(float width, int categoryCount, int seriesCount, float gap, float maximum)
    {
        if (categoryCount <= 0 || seriesCount <= 0 || !(width > 0f))
        {
            return 0f;
        }

        var group = width / categoryCount * BarFill;
        var each = (group - MathF.Max(gap, 0f) * (seriesCount - 1)) / seriesCount;
        return MathF.Max(MathF.Min(each, MathF.Max(maximum, 1f)), 1f);
    }

    /// <summary>The left edge of series <paramref name="seriesIndex"/>'s bar in category <paramref name="category"/>: the group of bars sits centred in its band.</summary>
    public static float BarLeft(float left, float width, int category, int categoryCount, int seriesIndex, int seriesCount, float barWidth, float gap) =>
        BandCenter(left, width, category, categoryCount) - GroupWidth(seriesCount, barWidth, gap) * 0.5f + seriesIndex * (barWidth + gap);

    /// <summary>The width of a group of <paramref name="seriesCount"/> bars <paramref name="gap"/> pixels apart.</summary>
    public static float GroupWidth(int seriesCount, float barWidth, float gap) =>
        seriesCount <= 0 ? 0f : seriesCount * barWidth + (seriesCount - 1) * MathF.Max(gap, 0f);

    /// <summary>
    /// Every how many categories a label fits when labels are <paramref name="spacing"/> pixels apart, the widest is
    /// <paramref name="widest"/> pixels and two need <paramref name="gap"/> pixels between them; 1 labels every one.
    /// </summary>
    public static int LabelStride(float spacing, float widest, float gap)
    {
        if (!(spacing > 0f) || !float.IsFinite(spacing))
        {
            return 1;
        }

        var stride = MathF.Ceiling((MathF.Max(widest, 0f) + MathF.Max(gap, 0f)) / spacing);
        return stride >= int.MaxValue ? int.MaxValue : Math.Max((int)stride, 1);
    }

    /// <summary>
    /// Finds the next run of consecutive finite values at or after <paramref name="cursor"/>, which a line connects
    /// without a break, and moves the cursor past it. False when no finite value is left. A lone finite value between
    /// two gaps is a run of one.
    /// </summary>
    public static bool NextRun(ReadOnlySpan<float> values, ref int cursor, out int start, out int length)
    {
        var index = Math.Max(cursor, 0);
        while (index < values.Length && !float.IsFinite(values[index]))
        {
            index++;
        }

        start = index;
        while (index < values.Length && float.IsFinite(values[index]))
        {
            index++;
        }

        length = index - start;
        cursor = index;
        return length > 0;
    }

    /// <summary>The angle that spans <paramref name="pixels"/> of arc at <paramref name="radius"/>; zero for a radius of zero or less.</summary>
    public static float GapAngle(float pixels, float radius) =>
        radius > 0f && pixels > 0f ? pixels / radius : 0f;

    /// <summary>
    /// A donut's segments: each finite positive value takes its share of the full turn, in order and clockwise from
    /// <paramref name="startAngle"/>, and gives up <paramref name="gapAngle"/> of it to the gap after it, half on each
    /// side, so the gaps line up between neighbours; a segment smaller than the gap sweeps nothing and starts at its middle.
    /// A lone segment keeps the whole ring. A value that is not finite or
    /// not positive takes no room and sweeps nothing. Writes as many entries as the shortest of the three spans holds
    /// and returns that count; every sweep is zero when nothing is positive.
    /// </summary>
    public static int Segments(ReadOnlySpan<float> values, float startAngle, float gapAngle, Span<float> starts, Span<float> sweeps)
    {
        var count = Math.Min(values.Length, Math.Min(starts.Length, sweeps.Length));
        var total = Total(values, out var positive);
        var gap = positive > 1 ? Math.Clamp(gapAngle, 0f, FullTurn) : 0f;
        var cursor = startAngle;
        for (var index = 0; index < count; index++)
        {
            var share = Share(values[index], total);
            starts[index] = cursor + MathF.Min(gap, share) * 0.5f;
            sweeps[index] = MathF.Max(share - gap, 0f);
            cursor += share;
        }

        return count;
    }

    /// <summary>The angle <paramref name="value"/> takes of a full turn when the positive finite values sum to <paramref name="total"/>.</summary>
    public static float Share(float value, float total) =>
        float.IsFinite(value) && value > 0f && total > 0f ? value / total * FullTurn : 0f;

    /// <summary>The sum of the finite positive values, the ones a donut draws, and how many there are.</summary>
    public static float Total(ReadOnlySpan<float> values, out int positive)
    {
        var total = 0f;
        positive = 0;
        for (var index = 0; index < values.Length; index++)
        {
            var value = values[index];
            if (!float.IsFinite(value) || value <= 0f)
            {
                continue;
            }

            total += value;
            positive++;
        }

        return float.IsFinite(total) ? total : 0f;
    }
}
