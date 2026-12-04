using System;
using System.Numerics;

namespace Glasswork.Charts;

/// <summary>
/// What the pointer is over: the nearest category of a line or area, the category band and the bar of a bar chart,
/// and the segment of a donut. Every test answers -1 when the pointer is over nothing, and they lay data out exactly
/// as <see cref="ChartGeometry"/> does.
/// </summary>
public static class ChartHitTest
{
    /// <summary>The category whose point is nearest <paramref name="x"/> when <paramref name="count"/> points span <paramref name="width"/> from <paramref name="left"/>; -1 outside that span or without points.</summary>
    public static int NearestPoint(float left, float width, int count, float x)
    {
        if (count <= 0 || !(x >= left && x <= left + width))
        {
            return -1;
        }

        if (count == 1 || !(width > 0f))
        {
            return 0;
        }

        var index = (int)MathF.Round((x - left) / width * (count - 1));
        return Math.Clamp(index, 0, count - 1);
    }

    /// <summary>The band under <paramref name="x"/> when <paramref name="count"/> bands share <paramref name="width"/> from <paramref name="left"/>; -1 outside them.</summary>
    public static int Band(float left, float width, int count, float x)
    {
        if (count <= 0 || !(width > 0f) || !(x >= left && x < left + width))
        {
            return -1;
        }

        return Math.Min((int)((x - left) / width * count), count - 1);
    }

    /// <summary>
    /// The series whose bar spans <paramref name="x"/> in the band under it, laid out as
    /// <see cref="ChartGeometry.BarLeft"/> does, or -1 between bars; <paramref name="category"/> is the band, -1 outside
    /// every band.
    /// </summary>
    public static int Bar(float left, float width, int categoryCount, int seriesCount, float barWidth, float gap, float x, out int category)
    {
        category = Band(left, width, categoryCount, x);
        if (category < 0 || seriesCount <= 0 || !(barWidth > 0f))
        {
            return -1;
        }

        var groupLeft = ChartGeometry.BarLeft(left, width, category, categoryCount, 0, seriesCount, barWidth, gap);
        var pitch = barWidth + MathF.Max(gap, 0f);
        var offset = x - groupLeft;
        if (offset < 0f)
        {
            return -1;
        }

        var seriesIndex = (int)(offset / pitch);
        if (seriesIndex >= seriesCount || offset - seriesIndex * pitch > barWidth)
        {
            return -1;
        }

        return seriesIndex;
    }

    /// <summary>
    /// The donut segment under <paramref name="point"/>: between <paramref name="innerRadius"/> and
    /// <paramref name="outerRadius"/> of <paramref name="center"/>, in the share of the turn the segment takes as
    /// <see cref="ChartGeometry.Segments"/> lays it out from <paramref name="startAngle"/>, its gaps included, so the
    /// pointer never falls between two segments. -1 off the ring or when nothing is positive.
    /// </summary>
    public static int Segment(ReadOnlySpan<float> values, float startAngle, Vector2 center, float innerRadius, float outerRadius, Vector2 point)
    {
        var offset = point - center;
        var distance = offset.Length();
        if (distance < innerRadius || distance > outerRadius)
        {
            return -1;
        }

        var total = ChartGeometry.Total(values, out _);
        if (!(total > 0f))
        {
            return -1;
        }

        var angle = (MathF.Atan2(offset.Y, offset.X) - startAngle) % ChartGeometry.FullTurn;
        if (angle < 0f)
        {
            angle += ChartGeometry.FullTurn;
        }

        var end = 0f;
        var last = -1;
        for (var index = 0; index < values.Length; index++)
        {
            var share = ChartGeometry.Share(values[index], total);
            if (share <= 0f)
            {
                continue;
            }

            last = index;
            end += share;
            if (angle < end)
            {
                return index;
            }
        }

        return last;
    }
}
