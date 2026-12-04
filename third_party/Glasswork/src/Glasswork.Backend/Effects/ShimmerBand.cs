using System;
using System.Numerics;
using Glasswork.Effects;

namespace Glasswork.Backend.Effects;

internal readonly struct ShimmerBand
{
    // The band leans like a forward slash: its line moves this many pixels to the right per pixel up the screen.
    public const float Lean = 0.35f;

    // A sweep's band is this share of its area's width, so a page and a single block both read as one soft wave.
    public const float WidthShare = 0.3f;

    public ShimmerBand(Vector2 origin, float center, float width)
    {
        Origin = origin;
        Center = center;
        Width = width;
    }

    public Vector2 Origin { get; }

    public float Center { get; }

    public float Width { get; }

    public static ShimmerBand Across(Rect area, double time) => Across(area, time, MathF.Max(0f, area.Width) * WidthShare);

    public static ShimmerBand Across(Rect area, double time, float width)
    {
        var span = MathF.Max(0f, area.Width) + MathF.Max(0f, area.Height) * Lean;
        return new ShimmerBand(area.Min, ShimmerMath.BandCenter(time, span, width), width);
    }

    public float Position(Vector2 point) => point.X - Origin.X + (point.Y - Origin.Y) * Lean;

    public float Intensity(Vector2 point) => ShimmerMath.Intensity(Position(point) - Center, Width);

    public bool Reaches(Rect rect) =>
        Width > 0f && Center + Width * 0.5f > Position(rect.Min) && Center - Width * 0.5f < Position(rect.Max);
}
