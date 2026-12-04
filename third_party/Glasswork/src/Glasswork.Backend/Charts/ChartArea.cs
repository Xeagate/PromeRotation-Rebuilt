using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Glasswork.Backend.Charts;

internal static class ChartArea
{
    public const int MaxPiecePoints = 6;

    // The fill is one convex piece per segment drawn without ImGui's anti-aliased fringe, so neighbouring pieces meet
    // edge to edge without a seam; the line drawn over it covers the top edge. Each vertex then takes the gradient's
    // alpha at its own height, which interpolates exactly because every piece lies on one side of the baseline. The
    // gradient runs from the run's farthest point to the baseline, so a low series is as present as a high one.
    public static void Fill(ImDrawListPtr drawList, ReadOnlySpan<Vector2> points, float baseline, Color color, float topAlpha)
    {
        if (drawList.IsNull || points.Length < 2)
        {
            return;
        }

        ref var vertices = ref drawList.VtxBuffer;
        var firstVertex = vertices.Size;
        var flags = drawList.Flags;
        drawList.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
        Span<Vector2> piece = stackalloc Vector2[MaxPiecePoints];
        var white = Color.White.ToAbgr();
        for (var index = 0; index + 1 < points.Length; index++)
        {
            var firstCount = Pieces(points[index], points[index + 1], baseline, piece, out var secondCount);
            drawList.AddConvexPolyFilled(ref piece[0], firstCount, white);
            if (secondCount > 0)
            {
                drawList.AddConvexPolyFilled(ref piece[firstCount], secondCount, white);
            }
        }

        drawList.Flags = flags;
        var lastVertex = vertices.Size;
        Reach(points, baseline, out var above, out var below);
        for (var index = firstVertex; index < lastVertex; index++)
        {
            ref var vertex = ref vertices.Ref(index);
            vertex.Col = color.MultiplyAlpha(topAlpha * Strength(vertex.Pos.Y, baseline, above, below)).ToAbgr();
        }
    }

    public static void Reach(ReadOnlySpan<Vector2> points, float baseline, out float above, out float below)
    {
        above = 0f;
        below = 0f;
        for (var index = 0; index < points.Length; index++)
        {
            var distance = baseline - points[index].Y;
            above = MathF.Max(above, distance);
            below = MathF.Max(below, -distance);
        }
    }

    public static float Strength(float y, float baseline, float above, float below)
    {
        var distance = baseline - y;
        var extent = distance >= 0f ? above : below;
        return extent > 0f ? Math.Clamp(MathF.Abs(distance) / extent, 0f, 1f) : 0f;
    }

    public static int Pieces(Vector2 from, Vector2 to, float baseline, Span<Vector2> points, out int secondCount)
    {
        var fromSide = from.Y - baseline;
        var toSide = to.Y - baseline;
        if (fromSide * toSide < 0f)
        {
            var crossing = fromSide / (fromSide - toSide);
            var cross = new Vector2(from.X + (to.X - from.X) * crossing, baseline);
            points[0] = from;
            points[1] = cross;
            points[2] = new Vector2(from.X, baseline);
            points[3] = cross;
            points[4] = to;
            points[5] = new Vector2(to.X, baseline);
            secondCount = 3;
            return 3;
        }

        points[0] = from;
        points[1] = to;
        points[2] = new Vector2(to.X, baseline);
        points[3] = new Vector2(from.X, baseline);
        secondCount = 0;
        return 4;
    }
}
