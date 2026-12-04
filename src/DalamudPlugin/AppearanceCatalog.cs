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
        return accent is > 0 and <= 0xFFFFFF ? look.WithAccent(Color.FromHex(accent)) : look;
    }

    internal static Look Resolve(string? storedName) =>
        Looks.FirstOrDefault(look => string.Equals(look.Name, storedName, StringComparison.Ordinal)) ?? Looks[0];
}
