using System;
using System.Collections.Generic;
using System.Globalization;

namespace Glasswork.Backend;

/// <summary>
/// Turns what an item's or an action's sheet rows say into a <see cref="GameTooltipContent"/>, once per id, with
/// every choice made here and tested without the game: which stats show, how they read, what the badge says. The icon
/// and the title colour are left for the caller, which knows the texture and the frame's Look.
/// </summary>
internal static class GameTooltipBuilder
{
    /// <summary>The game's high quality mark, U+E03C in its private use area, which the game's font and the host's fonts draw.</summary>
    public const char HighQualityGlyph = (char)0xE03C;

    /// <summary>The PrimaryCostType that spends MP; its value is in hundreds of MP.</summary>
    public const byte ManaCostType = 3;

    private const int ManaPerCostUnit = 100;
    private const string SecondsFormat = "0.00";

    /// <summary>
    /// The tooltip of an item: its name (with the high quality mark when <paramref name="highQuality"/> is asked for
    /// and the item can be high quality), its category, and for equipment the item level as the badge and a grid of
    /// who wears it and from which level, the damage, delay, defense and block columns that are not zero, then every
    /// base parameter as a bonus, each raised by high quality and highlighted where it adds to it; then the
    /// description. Stat names come from <paramref name="names"/> (the BaseParam sheet in the client's language).
    /// </summary>
    public static GameTooltipContent Item(ItemFacts facts, bool highQuality, int language, ParameterNames names)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(names);
        var quality = highQuality && facts.CanBeHighQuality;
        var content = new GameTooltipContent
        {
            Title = quality ? string.Concat(facts.Name, " ", HighQualityGlyph.ToString()) : facts.Name,
            Subtitle = Text(facts.Category),
            Description = Text(facts.Description),
        };
        if (!facts.Equipment)
        {
            return content;
        }

        content.Badge = facts.ItemLevel > 0 ? string.Concat("i", facts.ItemLevel.ToString(CultureInfo.InvariantCulture)) : null;
        content.Stats = ItemStats(facts, quality, language, names);
        return content;
    }

    /// <summary>
    /// The tooltip of an action: its name, its category, the level that learns it as the badge, a grid of the cast time
    /// (instant when it has none), the recast time, the range and the radius when they are above zero and the MP cost
    /// when it spends MP, and the description.
    /// </summary>
    public static GameTooltipContent Action(ActionFacts facts, int language)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var stats = new List<GameTooltipStat>
        {
            new(GameTooltipText.Cast(language), facts.CastTenths > 0 ? Seconds(facts.CastTenths) : GameTooltipText.Instant(language)),
        };
        if (facts.RecastTenths > 0)
        {
            stats.Add(new GameTooltipStat(GameTooltipText.Recast(language), Seconds(facts.RecastTenths)));
        }

        if (facts.Range > 0)
        {
            stats.Add(new GameTooltipStat(GameTooltipText.Range(language), Yalms(facts.Range)));
        }

        if (facts.Radius > 0)
        {
            stats.Add(new GameTooltipStat(GameTooltipText.Radius(language), Yalms(facts.Radius)));
        }

        if (facts.CostType == ManaCostType && facts.CostValue > 0)
        {
            stats.Add(new GameTooltipStat(GameTooltipText.ManaCost(language), Whole(facts.CostValue * ManaPerCostUnit)));
        }

        return new GameTooltipContent
        {
            Title = facts.Name,
            Subtitle = Text(facts.Category),
            Badge = facts.Level > 0 ? Level(facts.Level, language) : null,
            Stats = stats.ToArray(),
            Description = Text(facts.Description),
        };
    }

    /// <summary>"Lv. 50" in the client's language.</summary>
    public static string Level(int level, int language) =>
        string.Concat(GameTooltipText.LevelPrefix(language), " ", level.ToString(CultureInfo.InvariantCulture));

    private static GameTooltipStat[] ItemStats(ItemFacts facts, bool quality, int language, ParameterNames names)
    {
        var bonuses = quality ? facts.HighQualityParameters : Array.Empty<ItemParameter>();
        var stats = new List<GameTooltipStat>();
        if (facts.EquipLevel > 0)
        {
            stats.Add(new GameTooltipStat(Text(facts.Jobs) ?? string.Empty, Level(facts.EquipLevel, language)));
        }

        AddColumn(stats, names, ItemParameters.PhysicalDamage, facts.PhysicalDamage, bonuses);
        AddColumn(stats, names, ItemParameters.MagicDamage, facts.MagicDamage, bonuses);
        if (facts.DelayMilliseconds > 0)
        {
            stats.Add(new GameTooltipStat(names(ItemParameters.Delay) ?? string.Empty, (facts.DelayMilliseconds / 1000f).ToString(SecondsFormat, CultureInfo.InvariantCulture)));
        }

        AddColumn(stats, names, ItemParameters.Defense, facts.Defense, bonuses);
        AddColumn(stats, names, ItemParameters.MagicDefense, facts.MagicDefense, bonuses);
        AddColumn(stats, names, ItemParameters.BlockStrength, facts.BlockStrength, bonuses);
        AddColumn(stats, names, ItemParameters.BlockRate, facts.BlockRate, bonuses);
        var parameters = facts.Parameters;
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var name = names(parameter.Id);
            if (parameter.Id == 0 || string.IsNullOrEmpty(name))
            {
                continue;
            }

            var bonus = ItemParameters.Bonus(bonuses, parameter.Id);
            stats.Add(new GameTooltipStat(name, string.Concat("+", Whole(parameter.Value + bonus)), bonus != 0));
        }

        return stats.ToArray();
    }

    private static void AddColumn(List<GameTooltipStat> stats, ParameterNames names, uint id, int value, ReadOnlySpan<ItemParameter> bonuses)
    {
        if (value <= 0)
        {
            return;
        }

        var name = names(id);
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        var bonus = ItemParameters.Bonus(bonuses, id);
        stats.Add(new GameTooltipStat(name, Whole(value + bonus), bonus != 0));
    }

    private static string Seconds(int tenths) => string.Concat((tenths / 10f).ToString(SecondsFormat, CultureInfo.InvariantCulture), "s");

    private static string Yalms(int yalms) => string.Concat(Whole(yalms), "y");

    private static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string? Text(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return text.Trim();
    }
}
