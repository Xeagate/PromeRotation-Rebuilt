using System.Numerics;

namespace Glasswork;

/// <summary>Padding or margin per edge, clockwise from the top, in the units of the rectangle it applies to.</summary>
/// <param name="Top">The top edge.</param>
/// <param name="Right">The right edge.</param>
/// <param name="Bottom">The bottom edge.</param>
/// <param name="Left">The left edge.</param>
public readonly record struct Insets(float Top, float Right, float Bottom, float Left)
{
    /// <summary>No inset on any edge.</summary>
    public static readonly Insets Zero = default;

    /// <summary>The same inset on every edge.</summary>
    public static Insets All(float amount) => new(amount, amount, amount, amount);

    /// <summary>One inset for the left and right edges and another for the top and bottom.</summary>
    public static Insets Symmetric(float horizontal, float vertical) => new(vertical, horizontal, vertical, horizontal);

    /// <summary>The left and right insets together: what they take from a width.</summary>
    public float Horizontal => Left + Right;

    /// <summary>The top and bottom insets together: what they take from a height.</summary>
    public float Vertical => Top + Bottom;

    /// <summary>The width and height the insets take from a size.</summary>
    public Vector2 Size => new(Horizontal, Vertical);

    /// <summary>True when no edge is inset.</summary>
    public bool IsZero => Top == 0f && Right == 0f && Bottom == 0f && Left == 0f;

    /// <summary>Every edge multiplied by a factor, as when going from logical units to pixels.</summary>
    public Insets Scaled(float factor) => new(Top * factor, Right * factor, Bottom * factor, Left * factor);

    /// <summary>The rectangle with these insets taken off each edge: the content box inside padding.</summary>
    public Rect Inset(Rect rect) => new(rect.Min + new Vector2(Left, Top), rect.Max - new Vector2(Right, Bottom));

    /// <summary>The rectangle with these insets added to each edge: the box a margin wraps around it.</summary>
    public Rect Outset(Rect rect) => new(rect.Min - new Vector2(Left, Top), rect.Max + new Vector2(Right, Bottom));
}
