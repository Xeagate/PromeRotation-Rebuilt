using System;
using System.Numerics;

namespace Glasswork.Glass;

/// <summary>A rounded rectangle, capsule or circle the glass is drawn as, in target pixels; with a thickness, the band just inside its edge.</summary>
/// <param name="Center">The middle of the shape.</param>
/// <param name="HalfSize">Half the width and half the height.</param>
/// <param name="Radius">The corner radius; half the short side makes a capsule or a circle.</param>
/// <param name="Thickness">0 fills the shape. Above 0 the shape is a ring: the band between the outer edge and an inner edge inset by this much. At or past the short half size the shape is filled again.</param>
public readonly record struct GlassShape(Vector2 Center, Vector2 HalfSize, float Radius, float Thickness = 0f)
{
    /// <summary>The top-left corner.</summary>
    public Vector2 Min => Center - HalfSize;

    /// <summary>The bottom-right corner.</summary>
    public Vector2 Max => Center + HalfSize;

    /// <summary>True when the thickness is above zero and under the short half size, so the glass is a band with a hollow.</summary>
    public bool IsRing => Thickness > 0f && Thickness < MathF.Min(HalfSize.X, HalfSize.Y);

    /// <summary>A shape from a rectangle's top-left corner and size.</summary>
    public static GlassShape FromRect(Vector2 min, Vector2 size, float radius) => new(min + size * 0.5f, size * 0.5f, radius);

    /// <summary>A shape from a rectangle.</summary>
    public static GlassShape FromRect(Rect rect, float radius) => FromRect(rect.Min, rect.Size, radius);

    /// <summary>A circle.</summary>
    public static GlassShape Circle(Vector2 center, float radius) => new(center, new Vector2(radius, radius), radius);

    /// <summary>A capsule: a rectangle whose short side is fully rounded.</summary>
    public static GlassShape Capsule(Vector2 min, Vector2 size) => FromRect(min, size, MathF.Min(size.X, size.Y) * 0.5f);

    /// <summary>A ring from its outer rectangle's top-left corner and size: the band of the thickness just inside that edge.</summary>
    public static GlassShape Ring(Vector2 min, Vector2 size, float radius, float thickness) => new(min + size * 0.5f, size * 0.5f, radius, thickness);

    /// <summary>A ring from its outer rectangle.</summary>
    public static GlassShape Ring(Rect outer, float radius, float thickness) => Ring(outer.Min, outer.Size, radius, thickness);

    /// <summary>The same shape moved by an offset; the thickness stays.</summary>
    public GlassShape Offset(Vector2 delta) => this with { Center = Center + delta };
}
