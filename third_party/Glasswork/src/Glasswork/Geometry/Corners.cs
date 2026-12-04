using System;
using System.Numerics;

namespace Glasswork;

/// <summary>A corner radius per corner, clockwise from the top left.</summary>
/// <param name="TopLeft">The top-left radius.</param>
/// <param name="TopRight">The top-right radius.</param>
/// <param name="BottomRight">The bottom-right radius.</param>
/// <param name="BottomLeft">The bottom-left radius.</param>
public readonly record struct Corners(float TopLeft, float TopRight, float BottomRight, float BottomLeft)
{
    /// <summary>Square corners.</summary>
    public static readonly Corners Zero = default;

    /// <summary>The same radius on every corner.</summary>
    public static Corners All(float radius) => new(radius, radius, radius, radius);

    /// <summary>Rounded on top, square below.</summary>
    public static Corners Top(float radius) => new(radius, radius, 0f, 0f);

    /// <summary>Rounded below, square on top.</summary>
    public static Corners Bottom(float radius) => new(0f, 0f, radius, radius);

    /// <summary>Rounded on the left, square on the right.</summary>
    public static Corners Left(float radius) => new(radius, 0f, 0f, radius);

    /// <summary>Rounded on the right, square on the left.</summary>
    public static Corners Right(float radius) => new(0f, radius, radius, 0f);

    /// <summary>The largest of the four radii.</summary>
    public float Max => MathF.Max(MathF.Max(TopLeft, TopRight), MathF.Max(BottomRight, BottomLeft));

    /// <summary>True when every corner has the same radius.</summary>
    public bool IsUniform => TopLeft == TopRight && TopRight == BottomRight && BottomRight == BottomLeft;

    /// <summary>True when no corner is rounded.</summary>
    public bool IsZero => Max <= 0f;

    /// <summary>Every radius multiplied by a factor.</summary>
    public Corners Scaled(float factor) =>
        new(TopLeft * factor, TopRight * factor, BottomRight * factor, BottomLeft * factor);

    /// <summary>Every radius limited to half the short side of a box, so adjacent corners never overlap.</summary>
    public Corners Clamped(Vector2 size)
    {
        var limit = MathF.Max(0f, MathF.Min(size.X, size.Y) * 0.5f);
        return new Corners(MathF.Min(TopLeft, limit), MathF.Min(TopRight, limit), MathF.Min(BottomRight, limit),
            MathF.Min(BottomLeft, limit));
    }

    /// <summary>A single radius applies to every corner.</summary>
    public static implicit operator Corners(float radius) => All(radius);
}
