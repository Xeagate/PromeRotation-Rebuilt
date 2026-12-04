using System;
using System.Diagnostics.CodeAnalysis;

namespace Glasswork;

public sealed partial class Look
{
    internal static readonly string[] BuiltInNameTable =
    [
        "neutral", "neutral-light", "liquid", "liquid-light", "eorzea", "eorzea-light",
        "minimal", "minimal-light", "high-contrast", "high-contrast-light", "retro", "retro-light",
        "classic", "classic-light", "clear-blue", "clear-blue-light", "clear-grey", "clear-grey-light",
        "clear-green", "clear-green-light", "clear-pink", "clear-pink-light", "aurora", "aurora-light",
        "catppuccin", "catppuccin-light", "nord", "nord-light",
    ];

    internal static readonly string[] FamilyNameTable =
    [
        "Neutral", "Liquid", "Eorzea", "Minimal", "High contrast", "Retro", "Classic", "Clear Blue", "Clear Grey", "Clear Green",
        "Clear Pink", "Aurora", "Catppuccin", "Nord",
    ];

    private static readonly Func<Look>[] BuiltInFactories =
    [
        NeutralDark, NeutralLight, Liquid, LiquidLight, Eorzea, EorzeaLight,
        Minimal, MinimalLight, HighContrast, HighContrastLight, Retro, RetroLight,
        Classic, ClassicLight, ClearBlue, ClearBlueLight, ClearGrey, ClearGreyLight,
        ClearGreen, ClearGreenLight, ClearPink, ClearPinkLight, Aurora, AuroraLight,
        Catppuccin, CatppuccinLight, Nord, NordLight,
    ];

    /// <summary>
    /// The names of the built-in Looks, each family's dark Look then its light one: <c>neutral</c>, <c>liquid</c>,
    /// <c>eorzea</c>, <c>minimal</c>, <c>high-contrast</c>, <c>retro</c>, <c>classic</c>, <c>clear-blue</c>,
    /// <c>clear-grey</c>, <c>clear-green</c>, <c>clear-pink</c>, <c>aurora</c>, <c>catppuccin</c> and <c>nord</c>, each
    /// followed by its <c>-light</c> name. <see cref="TryFromName"/> and a theme's <c>base</c> read them.
    /// </summary>
    public static ReadOnlySpan<string> BuiltInNames => BuiltInNameTable;

    /// <summary>A fresh copy of the built-in Look with one of the <see cref="BuiltInNames"/>, ignoring case.</summary>
    /// <param name="name">The Look's name, as <c>liquid-light</c> or <c>High-Contrast</c>.</param>
    /// <param name="look">A new Look the caller owns, or null when no built-in Look has that name.</param>
    /// <returns>True when the name is a built-in Look's.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
    public static bool TryFromName(string name, [NotNullWhen(true)] out Look? look)
    {
        ArgumentNullException.ThrowIfNull(name);
        var index = BuiltInIndex(name);
        look = index < 0 ? null : BuiltIn(index);
        return look != null;
    }

    internal static Look BuiltIn(int index) => BuiltInFactories[index]();

    internal static int BuiltInIndex(ReadOnlySpan<char> name)
    {
        for (var index = 0; index < BuiltInNameTable.Length; index++)
        {
            if (name.Equals(BuiltInNameTable[index], StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }
}
