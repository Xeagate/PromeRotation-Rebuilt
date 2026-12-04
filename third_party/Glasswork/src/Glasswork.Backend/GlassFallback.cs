using System;
using System.Numerics;
using Glasswork.Glass;

namespace Glasswork.Backend;

internal static class GlassFallback
{
    public const float ClearAlpha = 0.55f;
    public const float FrostedAlpha = 0.86f;
    public const float DarkRimAlpha = 0.2f;
    public const float LightRimAlpha = 0.12f;
    public static readonly Color DarkBase = new(0.05f, 0.05f, 0.06f);
    public static readonly Color LightBase = new(0.95f, 0.95f, 0.97f);

    public static float Alpha(in GlassMaterial material)
    {
        var frost = Math.Clamp(material.Frost, 0f, 1f);
        var opacity = Math.Clamp(material.Opacity, 0f, 1f);
        return (ClearAlpha + (FrostedAlpha - ClearAlpha) * frost) * opacity;
    }

    public static Color Fill(in GlassMaterial material)
    {
        var baseColor = material.LightAppearance ? LightBase : DarkBase;
        var tint = material.Tint with { A = 1f };
        var tinted = Color.Lerp(baseColor, tint, Math.Clamp(material.TintAmount, 0f, 1f));
        return tinted with { A = Alpha(in material) };
    }

    public static Color Rim(in GlassMaterial material)
    {
        var opacity = Math.Clamp(material.Opacity, 0f, 1f);
        return material.LightAppearance
            ? Color.Black with { A = LightRimAlpha * opacity }
            : Color.White with { A = DarkRimAlpha * opacity };
    }

    public static bool IsCircle(in GlassShape shape)
    {
        const float Tolerance = 0.01f;
        var radius = MathF.Min(shape.HalfSize.X, shape.HalfSize.Y);
        return MathF.Abs(shape.HalfSize.X - shape.HalfSize.Y) <= Tolerance && shape.Radius >= radius - Tolerance;
    }

    public static float CornerRadius(in GlassShape shape) =>
        MathF.Max(0f, MathF.Min(shape.Radius, MathF.Min(shape.HalfSize.X, shape.HalfSize.Y)));

    public static Rect BandPath(in GlassShape shape)
    {
        var inset = new Vector2(shape.Thickness * 0.5f);
        return new Rect(shape.Min + inset, shape.Max - inset);
    }

    public static float BandRadius(in GlassShape shape) => MathF.Max(0f, CornerRadius(in shape) - shape.Thickness * 0.5f);
}
