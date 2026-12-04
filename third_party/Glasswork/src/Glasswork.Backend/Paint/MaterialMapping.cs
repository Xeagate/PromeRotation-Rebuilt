using System;
using Glasswork.Glass;

namespace Glasswork.Backend;

internal static class MaterialMapping
{
    public const float GlassFallbackAlpha = 0.85f;
    public const float ReducedTransparencyAmount = 1f;
    public const float ReducedTransparencyOpacityFloor = 0.75f;
    public const float ContrastBorderThickness = Accessible.ContrastBorderThickness;
    private const int FrostedBlurLevels = 4;

    public static bool UsesGlass(in MaterialSpec material, Look look) => material.IsGlass && !look.IncreaseContrast;

    public static bool IsLight(in MaterialSpec material, Look look) => material.Appearance switch
    {
        MaterialAppearance.Light => true,
        MaterialAppearance.Dark => false,
        _ => look.IsLight,
    };

    public static float Amount(in MaterialSpec material, Look look) =>
        look.ReduceTransparency ? ReducedTransparencyAmount : material.Amount ?? look.GlassAmount;

    public static float Opacity(Look look, float materialOpacity, float fade)
    {
        var own = Math.Clamp(materialOpacity, 0f, 1f);
        var floored = look.ReduceTransparency ? MathF.Max(own, ReducedTransparencyOpacityFloor) : own;
        return floored * Math.Clamp(fade, 0f, 1f);
    }

    public static GlassMaterial Glass(in MaterialSpec material, Look look, CornerStyle style, float scale, float opacity)
    {
        var result = GlassMaterial.ForAppearance(IsLight(in material, look), material.Kind == MaterialKind.ClearGlass);
        if (material.TintAmount > 0f)
        {
            result.Tint = material.Tint with { A = 1f };
            result.TintAmount = Math.Clamp(material.TintAmount, 0f, 1f);
        }

        result = result.WithAmount(Amount(in material, look));
        if (material.Kind == MaterialKind.Frosted)
        {
            result.Frost = 1f;
            result.BlurLevels = FrostedBlurLevels;
        }

        var intensity = MathF.Max(0f, material.Intensity);
        result.Bezel *= intensity;
        result.Depth *= intensity;
        result.Dispersion *= intensity;
        result = result.WithStyle(in look.Glass);
        result.Layered = material.Layered;
        result.Lens = Math.Clamp(material.Lens, 0f, 1f);
        result.Opacity = Opacity(look, result.Opacity, opacity);
        result.CornerExponent = CornerCurve.Exponent(style);
        return result.Scaled(scale);
    }

    public static Color Solid(in MaterialSpec material, Look look, float opacity)
    {
        var fill = material.Kind switch
        {
            MaterialKind.Solid or MaterialKind.Frosted => look.SecondaryBackground,
            MaterialKind.Glass => look.SecondaryBackground.MultiplyAlpha(GlassFallbackAlpha),
            MaterialKind.ClearGlass => look.Fill,
            _ => Color.Transparent,
        };
        if (!fill.IsVisible)
        {
            return fill;
        }

        if (material.TintAmount > 0f)
        {
            fill = Color.Lerp(fill, material.Tint with { A = fill.A }, Math.Clamp(material.TintAmount, 0f, 1f));
        }

        return Accessible.Surface(look, fill).MultiplyAlpha(Math.Clamp(opacity, 0f, 1f));
    }

    public static GlassShape Shape(Rect rect, Corners radius)
    {
        var limit = MathF.Max(0f, MathF.Min(rect.Width, rect.Height) * 0.5f);
        return GlassShape.FromRect(rect, Math.Clamp(radius.Max, 0f, limit));
    }
}
