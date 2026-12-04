using System.Numerics;

namespace Glasswork;

/// <summary>An axis-aligned rectangle, in screen pixels or logical units as the caller decides.</summary>
/// <param name="Min">The top-left corner.</param>
/// <param name="Max">The bottom-right corner.</param>
public readonly record struct Rect(Vector2 Min, Vector2 Max)
{
    /// <summary>A rectangle with no area at the origin.</summary>
    public static readonly Rect Empty = new(Vector2.Zero, Vector2.Zero);

    /// <summary>The left edge.</summary>
    public float X => Min.X;

    /// <summary>The top edge.</summary>
    public float Y => Min.Y;

    /// <summary>The width, negative when the corners are swapped.</summary>
    public float Width => Max.X - Min.X;

    /// <summary>The height, negative when the corners are swapped.</summary>
    public float Height => Max.Y - Min.Y;

    /// <summary>The width and height.</summary>
    public Vector2 Size => Max - Min;

    /// <summary>The middle point.</summary>
    public Vector2 Center => (Min + Max) * 0.5f;

    /// <summary>True when the rectangle has no area.</summary>
    public bool IsEmpty => Width <= 0f || Height <= 0f;

    /// <summary>A rectangle from its top-left corner and size.</summary>
    public static Rect FromSize(Vector2 min, Vector2 size) => new(min, min + size);

    /// <summary>A rectangle of the given size centred on a point.</summary>
    public static Rect FromCenter(Vector2 center, Vector2 size)
    {
        var half = size * 0.5f;
        return new Rect(center - half, center + half);
    }

    /// <summary>The rectangle shrunk by the same amount on every side.</summary>
    public Rect Inset(float amount) => Inset(new Vector2(amount, amount));

    /// <summary>The rectangle shrunk by an amount per axis.</summary>
    public Rect Inset(Vector2 amount) => new(Min + amount, Max - amount);

    /// <summary>The rectangle grown by the same amount on every side.</summary>
    public Rect Inflate(float amount) => Inset(-amount);

    /// <summary>The rectangle moved by an offset.</summary>
    public Rect Translate(Vector2 offset) => new(Min + offset, Max + offset);

    /// <summary>The rectangle scaled about its centre.</summary>
    public Rect Scaled(float factor)
    {
        var half = Size * (0.5f * factor);
        var center = Center;
        return new Rect(center - half, center + half);
    }

    /// <summary>Whether a point lies inside or on the edge.</summary>
    public bool Contains(Vector2 point) =>
        point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y;

    /// <summary>Whether two rectangles share any area.</summary>
    public bool Overlaps(Rect other) =>
        Min.X < other.Max.X && other.Min.X < Max.X && Min.Y < other.Max.Y && other.Min.Y < Max.Y;

    /// <summary>The shared area of two rectangles, or an empty rectangle at the nearest corner when they do not meet.</summary>
    public Rect Intersect(Rect other)
    {
        var min = Vector2.Max(Min, other.Min);
        var max = Vector2.Max(min, Vector2.Min(Max, other.Max));
        return new Rect(min, max);
    }

    /// <summary>The smallest rectangle holding both.</summary>
    public Rect Union(Rect other) => new(Vector2.Min(Min, other.Min), Vector2.Max(Max, other.Max));

    /// <summary>The point moved inside the rectangle if it was outside.</summary>
    public Vector2 Clamp(Vector2 point) => Vector2.Clamp(point, Min, Max);
}
