using System;
using System.Numerics;

namespace Glasswork.Backend;

/// <summary>Which record the pointer is over: the smallest one whose visible part holds it, the last drawn among equals.</summary>
internal static class InspectorHitTest
{
    /// <summary>The index <see cref="Find"/> returns when nothing is under the point.</summary>
    public const int None = -1;

    /// <summary>
    /// The index of the record with the smallest rect that holds <paramref name="point"/> inside its clip, ties going
    /// to the record drawn last; only records under <paramref name="rootWindow"/> count, or every record when it is
    /// zero. <see cref="None"/> when no record holds the point.
    /// </summary>
    public static int Find(ReadOnlySpan<InspectorRecord> records, Vector2 point, uint rootWindow)
    {
        var found = None;
        var smallest = float.PositiveInfinity;
        for (var index = 0; index < records.Length; index++)
        {
            ref readonly var record = ref records[index];
            if (rootWindow != 0 && record.RootWindow != rootWindow)
            {
                continue;
            }

            if (!record.Rect.Contains(point) || !record.Clip.Contains(point))
            {
                continue;
            }

            var area = record.Area;
            if (area > smallest)
            {
                continue;
            }

            found = index;
            smallest = area;
        }

        return found;
    }
}
