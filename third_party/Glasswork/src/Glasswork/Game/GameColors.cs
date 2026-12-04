namespace Glasswork.Game;

/// <summary>Colours the game gives meaning to, fitted to a Look so they stay readable on it.</summary>
public static class GameColors
{
    /// <summary>
    /// The colour an item of <paramref name="rarity"/> is named in on <paramref name="look"/>: the Look's label for
    /// common items (white on a dark Look), then a light green, blue, purple and pink after the game's own for uncommon,
    /// rare, relic and aetherial items, each moved darker on a light Look (or lighter on a dark one) until it holds 4.5:1
    /// against the background and against a card on it. An undefined rarity reads as common. Allocates nothing once the
    /// Look's colours are worked out.
    /// </summary>
    public static Color Rarity(Look look, ItemRarity rarity) => GamePalette.For(look).Rarity(rarity);
}
