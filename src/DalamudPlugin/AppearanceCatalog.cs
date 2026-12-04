using System;
using System.Collections.Generic;
using System.Linq;
using Glasswork;

namespace Xaiver.Dalamud;

internal sealed record AppearanceGroup(string Label, IReadOnlyList<string> Presets);

internal static class AppearanceCatalog
{
    internal const string Amethyst = "Amethyst Gold";

    internal static IReadOnlyList<AppearanceGroup> Groups { get; } = Array.AsReadOnly<AppearanceGroup>(
    [
        new("簡約", ["Neutral", "Classic", "Minimal"]),
        new("流光", ["Liquid"]),
        new("黑金紫晶", [Amethyst]),
        new("艾奧澤亞", ["Eorzea"]),
        new("極光", ["Aurora"]),
        new("高對比", ["High contrast"]),
        new("復古", ["Retro"]),
        new("柔霧", ["Catppuccin", "Nord"]),
        new("透明色系", ["Clear Blue", "Clear Grey", "Clear Green", "Clear Pink"]),
    ]);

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
        MakeAmethyst(false), MakeAmethyst(true),
    ]);

    internal const int Original = 0;
    internal const int Day = 1;
    internal const int Night = 2;

    internal static string FamilyOf(string name) =>
        name.EndsWith(" Light", StringComparison.OrdinalIgnoreCase) ? name[..^6] : name;

    internal static AppearanceGroup GroupFor(string? saved)
    {
        var family = FamilyOf(Resolve(saved).Name);
        return Groups.FirstOrDefault(group => group.Presets.Contains(family, StringComparer.OrdinalIgnoreCase)) ?? Groups[0];
    }

    internal static string SelectFamily(string family, string? previous, int variant)
    {
        var light = variant == Day || (variant is not Night && Resolve(previous).IsLight);
        return Resolve(family + (light ? " Light" : "")).Name;
    }

    private static Look MakeAmethyst(bool light)
    {
        var palette = light ? Look.LiquidLight() : Look.Liquid();
        palette.Name = light ? Amethyst + " Light" : Amethyst;
        palette.Background = Color.FromHex(light ? 0xF5EAE1u : 0x1B121Fu);
        palette.SecondaryBackground = Color.FromHex(light ? 0xFEF6EFu : 0x27192Cu);
        palette.TertiaryBackground = Color.FromHex(light ? 0xEADBE8u : 0x392440u);
        palette.Label = Color.FromHex(light ? 0x35213Au : 0xFBEDDCu);
        palette.SecondaryLabel = Color.FromHex(light ? 0x6A4A66u : 0xDFC1D9u);
        palette.TertiaryLabel = Color.FromHex(light ? 0x85677Au : 0xB493ACu);
        palette.Fill = Color.FromHex(light ? 0xC9B0CAu : 0x694370u).WithAlpha(.38f);
        palette.SecondaryFill = Color.FromHex(light ? 0xD7C0DAu : 0x503353u).WithAlpha(.30f);
        palette.Separator = Color.FromHex(light ? 0x9E6D36u : 0xD8AC78u).WithAlpha(.78f);
        return palette.WithAccent(Color.FromHex(light ? 0x7834A0u : 0xCA88F4u));
    }

    internal static bool IsLiquidPalette(string name) =>
        string.Equals(name, "Liquid", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "Liquid Light", StringComparison.OrdinalIgnoreCase);

    internal static Look ResolveNative(string? storedName, int variant, uint accent)
    {
        var palette = ResolveDisplay(storedName, variant, accent);
        var liquid = palette.IsLight ? Look.LiquidLight() : Look.Liquid();
        if (IsLiquidPalette(palette.Name) && accent == 0) return liquid;

        // Keep Liquid's actual materials, layout and motion; take color tokens from the selected palette.
        liquid.Name = palette.Name;
        liquid.Accent = palette.Accent;
        liquid.OnAccent = palette.OnAccent;
        liquid.Label = palette.Label;
        liquid.SecondaryLabel = palette.SecondaryLabel;
        liquid.TertiaryLabel = palette.TertiaryLabel;
        liquid.Background = palette.Background;
        liquid.SecondaryBackground = palette.SecondaryBackground;
        liquid.TertiaryBackground = palette.TertiaryBackground;
        liquid.Fill = palette.Fill;
        liquid.SecondaryFill = palette.SecondaryFill;
        liquid.Separator = palette.Separator;
        liquid.Destructive = palette.Destructive;
        liquid.Success = palette.Success;
        liquid.Warning = palette.Warning;
        liquid.Info = palette.Info;
        liquid.Link = palette.Link;
        liquid.ShadowColor = palette.ShadowColor;
        liquid.FocusRing = palette.FocusRing;
        liquid.ToggleOn = palette.ToggleOn;
        liquid.ToggleOff = palette.ToggleOff;
        liquid.InkOverLight = palette.InkOverLight;
        liquid.InkOverDark = palette.InkOverDark;
        return liquid;
    }

    internal static Look ResolveDisplay(string? storedName, int variant, uint accent)
    {
        var look = Resolve(storedName);
        if (variant is Day or Night)
        {
            var family = FamilyOf(look.Name);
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
