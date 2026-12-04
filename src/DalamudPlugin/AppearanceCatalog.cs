using System;
using System.Collections.Generic;
using System.Linq;
using Glasswork;

namespace Xaiver.Dalamud;

internal static class AppearanceCatalog
{
    internal static IReadOnlyList<Look> Looks { get; } = Array.AsReadOnly<Look>(
    [
        Look.NeutralDark(), Look.NeutralLight(),
        Look.Liquid(), Look.LiquidLight(),
        Look.Eorzea(), Look.EorzeaLight(),
        Look.Aurora(), Look.AuroraLight(),
        Look.Classic(), Look.ClassicLight(),
        Look.Minimal(), Look.MinimalLight(),
        Look.HighContrast(), Look.HighContrastLight(),
        Look.Retro(), Look.RetroLight(),
        Look.Catppuccin(), Look.CatppuccinLight(),
        Look.Nord(), Look.NordLight(),
        Look.ClearBlue(), Look.ClearBlueLight(),
        Look.ClearGrey(), Look.ClearGreyLight(),
        Look.ClearGreen(), Look.ClearGreenLight(),
        Look.ClearPink(), Look.ClearPinkLight(),
    ]);

    internal const int Original = 0;
    internal const int Day = 1;
    internal const int Night = 2;

    internal static Look ResolveNative(int variant) => variant == Day ? Look.LiquidLight() : Look.Liquid();

    internal static Look ResolveDisplay(string? storedName, int variant, uint accent)
    {
        var look = Resolve(storedName);
        if (variant is Day or Night)
        {
            var family = look.Name.EndsWith(" Light", StringComparison.OrdinalIgnoreCase)
                ? look.Name[..^6] : look.Name;
            var name = variant == Day ? family + " Light" : family;
            look = Looks.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? (variant == Day ? Look.NeutralLight() : Look.NeutralDark());
        }
        if (accent is not (> 0 and <= 0xFFFFFF)) return look;
        // A swatch is a palette, not only an accent. Tint all major surfaces while preserving
        // the selected light/dark family's luminance and deriving contrast-aware control colours.
        var hue = Color.FromHex(accent);
        var surfaces = look.Clone();
        surfaces.Background = Color.Lerp(look.Background, hue, 0.26f).WithAlpha(1f);
        surfaces.SecondaryBackground = Color.Lerp(look.SecondaryBackground, hue, 0.31f).WithAlpha(1f);
        surfaces.TertiaryBackground = Color.Lerp(look.TertiaryBackground, hue, 0.37f).WithAlpha(1f);
        surfaces.Fill = Color.Lerp(look.Fill.WithAlpha(1f), hue, 0.30f).WithAlpha(look.Fill.A);
        surfaces.Separator = Color.Lerp(look.Separator.WithAlpha(1f), hue, 0.28f).WithAlpha(look.Separator.A);
        if (Color.ContrastRatio(surfaces.Label, surfaces.TertiaryBackground) < 4.5f)
            surfaces.Label = Color.ContrastRatio(Color.White, surfaces.TertiaryBackground) >=
                Color.ContrastRatio(Color.Black, surfaces.TertiaryBackground) ? Color.White : Color.Black;
        return surfaces.WithAccent(hue);
    }

    internal static Look Resolve(string? storedName) =>
        Looks.FirstOrDefault(look => string.Equals(look.Name, storedName, StringComparison.OrdinalIgnoreCase)) ?? Looks[0];
}
