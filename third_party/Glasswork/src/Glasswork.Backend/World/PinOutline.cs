using System;
using System.Numerics;

namespace Glasswork.Backend;

/// <summary>
/// The teardrop a world marker draws: a round head over a point, joined to the point by the two lines tangent to the
/// head, as one convex polygon, clockwise on screen, starting at the tip. Pure geometry in screen pixels.
/// </summary>
internal static class PinOutline
{
    /// <summary>How far below the head's centre the tip sits, in head radii.</summary>
    public const float TipDistance = 1.8f;

    /// <summary>The most points <see cref="Build"/> writes: the tip and the head's arc.</summary>
    public const int MaxPoints = MaxArcSegments + 2;

    private const int MinArcSegments = 12;
    private const int MaxArcSegments = 48;

    // One arc segment per this many pixels of head radius keeps the chord error under a quarter pixel for heads up to
    // 240 pixels across the radius, far past any marker a plugin draws.
    private const float RadiusPerSegment = 0.75f;

    /// <summary>The head's centre for a pin of <paramref name="radius"/> whose tip is at <paramref name="tip"/>.</summary>
    public static Vector2 HeadCenter(Vector2 tip, float radius) => tip - new Vector2(0f, radius * TipDistance);

    /// <summary>The rect the pin covers: its head and its tip.</summary>
    public static Rect Bounds(Vector2 tip, float radius)
    {
        var center = HeadCenter(tip, radius);
        return new Rect(center - new Vector2(radius, radius), new Vector2(center.X + radius, tip.Y));
    }

    /// <summary>
    /// Writes the outline of a pin whose head of <paramref name="radius"/> is centred at <paramref name="center"/>
    /// and whose tip is <paramref name="tipDistance"/> below it (more than the radius, or the pin is just its head's
    /// arc). Returns the number of points written; a span of <see cref="MaxPoints"/> takes any pin.
    /// </summary>
    public static int Build(Span<Vector2> points, Vector2 center, float radius, float tipDistance)
    {
        var tangent = tipDistance > radius ? MathF.Acos(radius / tipDistance) : 0f;
        var segments = Math.Clamp((int)MathF.Ceiling(radius / RadiusPerSegment), MinArcSegments, MaxArcSegments);
        var start = MathF.PI * 0.5f + tangent;
        var sweep = MathF.Tau - 2f * tangent;
        var count = 0;
        if (tangent > 0f)
        {
            points[count++] = center + new Vector2(0f, tipDistance);
        }

        for (var segment = 0; segment <= segments; segment++)
        {
            var (sine, cosine) = MathF.SinCos(start + sweep * segment / segments);
            points[count++] = center + new Vector2(cosine, sine) * radius;
        }

        return count;
    }

    /// <summary>
    /// Writes the outline grown outward by <paramref name="inflation"/> pixels: the head's radius grows by it and the
    /// tip moves down so the tangent sides stay parallel to the original ones, which is what a shadow ring needs.
    /// </summary>
    public static int BuildInflated(Span<Vector2> points, Vector2 center, float radius, float tipDistance, float inflation) =>
        Build(points, center, radius + inflation, tipDistance + inflation * tipDistance / radius);
}
