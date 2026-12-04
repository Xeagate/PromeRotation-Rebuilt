using System;
using System.Numerics;

namespace Glasswork.Backend;

internal static class RoundedOutline
{
    public const int MinSegments = 3;
    public const int MaxSegments = 16;
    public const int MaxPoints = 4 * (MaxSegments + 1);
    public const float MaxChordError = 0.4f;
    private const int QuadPoints = 4;
    private const int CornerCount = 4;
    private const int TopLeft = 0;
    private const int TopRight = 1;
    private const int BottomRight = 2;
    private const int BottomLeft = 3;
    private const int DenseSamples = 4096;
    private const float SquareRadius = 0.01f;
    private const float CircleTolerance = 0.01f;
    private const float CoincidentDistance = 1e-3f;
    private const float QuarterTurn = MathF.PI * 0.5f;

    private static readonly StyleTables Circular = StyleTables.Build(CornerCurve.CircularExponent);
    private static readonly StyleTables Continuous = StyleTables.Build(CornerCurve.ContinuousExponent);

    public static int SegmentCount(float radius, bool circular)
    {
        var factor = circular ? Circular.ChordFactor : Continuous.ChordFactor;
        var segments = (int)MathF.Ceiling(MathF.Sqrt(MathF.Max(0f, radius) * factor / MaxChordError));
        return Math.Clamp(segments, MinSegments, MaxSegments);
    }

    public static float ArcLength(bool circular) => circular ? Circular.ArcLength : Continuous.ArcLength;

    public static ReadOnlySpan<Vector2> UnitCorner(bool circular, int segments) =>
        (circular ? Circular : Continuous).Corners[Math.Clamp(segments, MinSegments, MaxSegments) - MinSegments];

    public static int Build(Span<Vector2> points, Rect rect, Corners radius, CornerStyle style)
    {
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return WriteQuad(points, rect);
        }

        var limit = MathF.Min(rect.Width, rect.Height) * 0.5f;
        Span<CornerPlan> plans = stackalloc CornerPlan[CornerCount];
        plans[TopLeft] = Plan(radius.TopLeft, limit, style);
        plans[TopRight] = Plan(radius.TopRight, limit, style);
        plans[BottomRight] = Plan(radius.BottomRight, limit, style);
        plans[BottomLeft] = Plan(radius.BottomLeft, limit, style);
        var required = 0;
        for (var corner = 0; corner < CornerCount; corner++)
        {
            required += plans[corner].PointCount;
        }

        if (points.Length < required)
        {
            throw new ArgumentException($"The outline needs {required} points; the span holds {points.Length}.", nameof(points));
        }

        var count = 0;
        for (var corner = 0; corner < CornerCount; corner++)
        {
            count = AppendCorner(points, count, rect, plans[corner], corner);
        }

        if (count > 1 && Coincident(points[count - 1], points[0]))
        {
            count--;
        }

        return count;
    }

    public static int FixedPointCount(int segments) => CornerCount * (Math.Clamp(segments, MinSegments, MaxSegments) + 1);

    // The same outline as Build with every corner on the same number of segments and nothing merged, so concentric
    // outlines line up point for point and can be joined by strips (the glow's rings). A square corner repeats its point.
    public static int BuildFixed(Span<Vector2> points, Rect rect, Corners radius, CornerStyle style, int segments)
    {
        segments = Math.Clamp(segments, MinSegments, MaxSegments);
        var required = FixedPointCount(segments);
        if (points.Length < required)
        {
            throw new ArgumentException($"The outline needs {required} points; the span holds {points.Length}.", nameof(points));
        }

        var limit = MathF.Max(0f, MathF.Min(rect.Width, rect.Height) * 0.5f);
        var count = 0;
        for (var corner = 0; corner < CornerCount; corner++)
        {
            var plan = Plan(CornerRadius(radius, corner), limit, style);
            var center = plan.Segments == 0 ? SquareCorner(rect, corner) : CornerCenter(rect, plan.Radius, corner);
            var unit = UnitCorner(plan.Circular, segments);
            for (var index = 0; index < unit.Length; index++)
            {
                points[count++] = center + Orient(unit[index], corner) * plan.Radius;
            }
        }

        return count;
    }

    private static float CornerRadius(Corners radius, int corner) => corner switch
    {
        TopLeft => radius.TopLeft,
        TopRight => radius.TopRight,
        BottomRight => radius.BottomRight,
        _ => radius.BottomLeft,
    };

    private static int WriteQuad(Span<Vector2> points, Rect rect)
    {
        if (points.Length < QuadPoints)
        {
            throw new ArgumentException($"The outline needs {QuadPoints} points; the span holds {points.Length}.", nameof(points));
        }

        points[TopLeft] = rect.Min;
        points[TopRight] = new Vector2(rect.Max.X, rect.Min.Y);
        points[BottomRight] = rect.Max;
        points[BottomLeft] = new Vector2(rect.Min.X, rect.Max.Y);
        return QuadPoints;
    }

    private static CornerPlan Plan(float radius, float limit, CornerStyle style)
    {
        var clamped = Math.Clamp(radius, 0f, limit);
        if (clamped < SquareRadius)
        {
            return new CornerPlan(0f, 0, true);
        }

        var circular = style == CornerStyle.Circular || clamped >= limit - CircleTolerance;
        return new CornerPlan(clamped, SegmentCount(clamped, circular), circular);
    }

    private static int AppendCorner(Span<Vector2> points, int count, Rect rect, CornerPlan plan, int corner)
    {
        if (plan.Segments == 0)
        {
            return Append(points, count, SquareCorner(rect, corner));
        }

        var center = CornerCenter(rect, plan.Radius, corner);
        var unit = UnitCorner(plan.Circular, plan.Segments);
        for (var index = 0; index < unit.Length; index++)
        {
            count = Append(points, count, center + Orient(unit[index], corner) * plan.Radius);
        }

        return count;
    }

    private static int Append(Span<Vector2> points, int count, Vector2 point)
    {
        if (count > 0 && Coincident(points[count - 1], point))
        {
            return count;
        }

        points[count] = point;
        return count + 1;
    }

    private static Vector2 SquareCorner(Rect rect, int corner) => corner switch
    {
        TopLeft => rect.Min,
        TopRight => new Vector2(rect.Max.X, rect.Min.Y),
        BottomRight => rect.Max,
        _ => new Vector2(rect.Min.X, rect.Max.Y),
    };

    private static Vector2 CornerCenter(Rect rect, float radius, int corner) => corner switch
    {
        TopLeft => new Vector2(rect.Min.X + radius, rect.Min.Y + radius),
        TopRight => new Vector2(rect.Max.X - radius, rect.Min.Y + radius),
        BottomRight => new Vector2(rect.Max.X - radius, rect.Max.Y - radius),
        _ => new Vector2(rect.Min.X + radius, rect.Max.Y - radius),
    };

    private static Vector2 Orient(Vector2 unit, int corner) => corner switch
    {
        TopLeft => new Vector2(-unit.X, -unit.Y),
        TopRight => new Vector2(unit.Y, -unit.X),
        BottomRight => unit,
        _ => new Vector2(-unit.Y, unit.X),
    };

    private static bool Coincident(Vector2 first, Vector2 second) =>
        MathF.Abs(first.X - second.X) <= CoincidentDistance && MathF.Abs(first.Y - second.Y) <= CoincidentDistance;

    private static Vector2 PointAt(float exponent, float angle)
    {
        if (angle <= 0f)
        {
            return new Vector2(1f, 0f);
        }

        if (angle >= QuarterTurn)
        {
            return new Vector2(0f, 1f);
        }

        var cosine = MathF.Max(0f, MathF.Cos(angle));
        var sine = MathF.Max(0f, MathF.Sin(angle));
        var scale = MathF.Pow(MathF.Pow(cosine, exponent) + MathF.Pow(sine, exponent), -1f / exponent);
        return new Vector2(cosine * scale, sine * scale);
    }

    private static float MaxCurvature(float exponent) =>
        (exponent - 1f) * MathF.Pow(2f, 1f / exponent) / MathF.Sqrt(2f);

    private readonly record struct CornerPlan(float Radius, int Segments, bool Circular)
    {
        public int PointCount => Segments == 0 ? 1 : Segments + 1;
    }

    private sealed class StyleTables
    {
        public readonly Vector2[][] Corners;
        public readonly float ArcLength;
        public readonly float ChordFactor;

        private StyleTables(Vector2[][] corners, float arcLength, float chordFactor)
        {
            Corners = corners;
            ArcLength = arcLength;
            ChordFactor = chordFactor;
        }

        public static StyleTables Build(float exponent)
        {
            var cumulative = new float[DenseSamples + 1];
            var previous = PointAt(exponent, 0f);
            for (var sample = 1; sample <= DenseSamples; sample++)
            {
                var current = PointAt(exponent, sample * QuarterTurn / DenseSamples);
                cumulative[sample] = cumulative[sample - 1] + Vector2.Distance(previous, current);
                previous = current;
            }

            var arcLength = cumulative[DenseSamples];
            var corners = new Vector2[MaxSegments - MinSegments + 1][];
            for (var segments = MinSegments; segments <= MaxSegments; segments++)
            {
                corners[segments - MinSegments] = BuildCorner(exponent, segments, cumulative, arcLength);
            }

            return new StyleTables(corners, arcLength, arcLength * arcLength * MaxCurvature(exponent) / 8f);
        }

        private static Vector2[] BuildCorner(float exponent, int segments, float[] cumulative, float arcLength)
        {
            var points = new Vector2[segments + 1];
            points[0] = new Vector2(1f, 0f);
            points[segments] = new Vector2(0f, 1f);
            var sample = 0;
            for (var index = 1; index < segments; index++)
            {
                var target = arcLength * index / segments;
                while (sample < DenseSamples - 1 && cumulative[sample + 1] < target)
                {
                    sample++;
                }

                var span = cumulative[sample + 1] - cumulative[sample];
                var fraction = span > 0f ? (target - cumulative[sample]) / span : 0f;
                points[index] = PointAt(exponent, (sample + fraction) * QuarterTurn / DenseSamples);
            }

            return points;
        }
    }
}
