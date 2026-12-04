using System;

namespace Glasswork.Charts;

/// <summary>
/// The series colours of a Look. The first five are its tokens in a fixed order, <see cref="Look.Accent"/>,
/// <see cref="Look.Info"/>, <see cref="Look.Success"/>, <see cref="Look.Warning"/> and <see cref="Look.Destructive"/>;
/// every later one is the accent turned around the hue circle by one more <see cref="GoldenAngle"/>, so neighbours never
/// share a hue, and moved lighter on a dark background or darker on a light one until it holds
/// <see cref="MinimumContrast"/> against <see cref="Look.Background"/>, as far as it can without washing out.
/// </summary>
public static class ChartPalette
{
    /// <summary>The hue step between two derived colours in degrees: the golden angle, 360 times one minus the inverse golden ratio.</summary>
    public const float GoldenAngle = 137.50776f;

    /// <summary>The contrast every derived colour keeps against the background where it can: the bar every Look holds its secondary labels to.</summary>
    public const float MinimumContrast = 4.5f;

    /// <summary>How many series take a Look token before the derived colours start.</summary>
    public const int TokenCount = 5;

    private const float FullTurn = 360f;
    private const float SextantDegrees = 60f;
    private const int SearchSteps = 20;

    // Past these lightnesses a hue reads as black or white, so the contrast search stops there.
    private const float LightnessFloor = 0.25f;
    private const float LightnessCeiling = 0.85f;

    // sqrt(1.05 * 0.05) - 0.05: the relative luminance black and white contrast with equally; darker backgrounds take lighter series.
    private const float EvenContrastLuminance = 0.17913f;

    /// <summary>The colour of the series at <paramref name="index"/> (zero based) under <paramref name="look"/>; a negative index reads as zero.</summary>
    public static Color Series(Look look, int index)
    {
        ArgumentNullException.ThrowIfNull(look);
        switch (Math.Max(index, 0))
        {
            case 0:
                return look.Accent;
            case 1:
                return look.Info;
            case 2:
                return look.Success;
            case 3:
                return look.Warning;
            case 4:
                return look.Destructive;
            default:
                var turns = index - TokenCount + 1;
                var rotated = RotateHue(look.Accent, turns * GoldenAngle % FullTurn);
                return KeepContrast(rotated, look.Background, MinimumContrast);
        }
    }

    /// <summary>The colour a series draws in: its own when it has one, else the palette's for its position.</summary>
    public static Color For(Look look, in ChartSeries series, int index) => series.Color ?? Series(look, index);

    internal static Color RotateHue(Color color, float degrees)
    {
        var (hue, saturation, lightness) = ToHsl(color);
        var turned = (hue + degrees) % FullTurn;
        return FromHsl(turned < 0f ? turned + FullTurn : turned, saturation, lightness, color.A);
    }

    internal static Color KeepContrast(Color color, Color background, float target)
    {
        if (Color.ContrastRatio(color, background) >= target)
        {
            return color;
        }

        var (hue, saturation, lightness) = ToHsl(color);
        var lighten = background.RelativeLuminance < EvenContrastLuminance;
        var limit = lighten ? LightnessCeiling : LightnessFloor;
        if (lighten ? lightness >= limit : lightness <= limit)
        {
            return color;
        }

        var extreme = FromHsl(hue, saturation, limit, color.A);
        if (Color.ContrastRatio(extreme, background) < target)
        {
            return extreme;
        }

        var failing = lightness;
        var passing = limit;
        for (var step = 0; step < SearchSteps; step++)
        {
            var middle = (failing + passing) * 0.5f;
            if (Color.ContrastRatio(FromHsl(hue, saturation, middle, color.A), background) >= target)
            {
                passing = middle;
                continue;
            }

            failing = middle;
        }

        return FromHsl(hue, saturation, passing, color.A);
    }

    internal static (float Hue, float Saturation, float Lightness) ToHsl(Color color)
    {
        var maximum = MathF.Max(color.R, MathF.Max(color.G, color.B));
        var minimum = MathF.Min(color.R, MathF.Min(color.G, color.B));
        var lightness = (maximum + minimum) * 0.5f;
        var chroma = maximum - minimum;
        if (chroma <= 0f)
        {
            return (0f, 0f, lightness);
        }

        var saturation = chroma / (1f - MathF.Abs(2f * lightness - 1f));
        float sextant;
        if (maximum <= color.R)
        {
            sextant = (color.G - color.B) / chroma;
        }
        else if (maximum <= color.G)
        {
            sextant = (color.B - color.R) / chroma + 2f;
        }
        else
        {
            sextant = (color.R - color.G) / chroma + 4f;
        }

        var hue = sextant * SextantDegrees;
        return (hue < 0f ? hue + FullTurn : hue, Math.Clamp(saturation, 0f, 1f), lightness);
    }

    internal static Color FromHsl(float hue, float saturation, float lightness, float alpha)
    {
        var chroma = (1f - MathF.Abs(2f * lightness - 1f)) * saturation;
        var sextant = hue / SextantDegrees;
        var second = chroma * (1f - MathF.Abs(sextant % 2f - 1f));
        var match = lightness - chroma * 0.5f;
        var (red, green, blue) = (int)sextant switch
        {
            0 => (chroma, second, 0f),
            1 => (second, chroma, 0f),
            2 => (0f, chroma, second),
            3 => (0f, second, chroma),
            4 => (second, 0f, chroma),
            _ => (chroma, 0f, second),
        };

        return new Color(Math.Clamp(red + match, 0f, 1f), Math.Clamp(green + match, 0f, 1f), Math.Clamp(blue + match, 0f, 1f), alpha);
    }
}
