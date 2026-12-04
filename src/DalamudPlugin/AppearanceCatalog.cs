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

    internal static Look Resolve(string? storedName) =>
        Looks.FirstOrDefault(look => string.Equals(look.Name, storedName, StringComparison.Ordinal)) ?? Looks[0];
}
