using System;
using System.Numerics;

namespace Glasswork.Backend;

internal static class TreeChevron
{
    public const int PointCount = 3;

    private const float QuarterTurn = MathF.PI * 0.5f;
    private const float HalfTurn = MathF.PI;

    public static float OpenAngle(float openAmount) => Math.Clamp(openAmount, 0f, 1f) * QuarterTurn;

    public static float SortAngle(float descendingAmount) => -QuarterTurn + Math.Clamp(descendingAmount, 0f, 1f) * HalfTurn;

    public static void Write(Vector2 center, float width, float angle, Span<Vector2> points)
    {
        var half = width * 0.5f;
        var quarter = width * 0.25f;
        var cosine = MathF.Cos(angle);
        var sine = MathF.Sin(angle);
        points[0] = center + Rotate(new Vector2(-quarter, -half), cosine, sine);
        points[1] = center + Rotate(new Vector2(quarter, 0f), cosine, sine);
        points[2] = center + Rotate(new Vector2(-quarter, half), cosine, sine);
    }

    private static Vector2 Rotate(Vector2 point, float cosine, float sine) =>
        new(point.X * cosine - point.Y * sine, point.X * sine + point.Y * cosine);
}
