using System;

namespace Glasswork.Backend;

/// <summary>A base parameter on an item (an Item sheet BaseParam column and its value), by the BaseParam sheet's row id.</summary>
/// <param name="Id">The BaseParam row: 1 Strength, 12 Physical Damage, 44 Determination.</param>
/// <param name="Value">The amount.</param>
internal readonly record struct ItemParameter(uint Id, int Value);

/// <summary>What an Item sheet row says, read as plain values so <see cref="GameTooltipBuilder"/> can lay it out without the game.</summary>
internal sealed class ItemFacts
{
    /// <summary>The item's name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The ItemUICategory name: "Gladiator's Arm", "Medicine".</summary>
    public string? Category { get; init; }

    /// <summary>The Rarity column.</summary>
    public byte Rarity { get; init; }

    /// <summary>The CanBeHq column.</summary>
    public bool CanBeHighQuality { get; init; }

    /// <summary>True when the item has an equip slot.</summary>
    public bool Equipment { get; init; }

    /// <summary>The LevelItem row: the item level.</summary>
    public uint ItemLevel { get; init; }

    /// <summary>The LevelEquip column: the level needed to wear it.</summary>
    public byte EquipLevel { get; init; }

    /// <summary>The ClassJobCategory name of who may wear it: "GLA PLD".</summary>
    public string? Jobs { get; init; }

    /// <summary>The DamagePhys column.</summary>
    public int PhysicalDamage { get; init; }

    /// <summary>The DamageMag column.</summary>
    public int MagicDamage { get; init; }

    /// <summary>The Delayms column: the auto-attack delay in milliseconds.</summary>
    public int DelayMilliseconds { get; init; }

    /// <summary>The DefensePhys column.</summary>
    public int Defense { get; init; }

    /// <summary>The DefenseMag column.</summary>
    public int MagicDefense { get; init; }

    /// <summary>The Block column: block strength.</summary>
    public int BlockStrength { get; init; }

    /// <summary>The BlockRate column.</summary>
    public int BlockRate { get; init; }

    /// <summary>The BaseParam and BaseParamValue columns, in order, empty slots left out.</summary>
    public ItemParameter[] Parameters { get; init; } = [];

    /// <summary>The BaseParamSpecial and BaseParamValueSpecial columns: what high quality adds, empty slots left out.</summary>
    public ItemParameter[] HighQualityParameters { get; init; } = [];

    /// <summary>The description as plain text.</summary>
    public string? Description { get; init; }
}

/// <summary>What an Action sheet row and its ActionTransient row say, read as plain values for <see cref="GameTooltipBuilder"/>.</summary>
internal sealed class ActionFacts
{
    /// <summary>The action's name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The ActionCategory name: "Spell", "Ability", "Weaponskill".</summary>
    public string? Category { get; init; }

    /// <summary>The ClassJobLevel column: the level that learns it, 0 for none.</summary>
    public byte Level { get; init; }

    /// <summary>The Cast100ms column: the cast time in tenths of a second, 0 for an instant action.</summary>
    public int CastTenths { get; init; }

    /// <summary>The Recast100ms column: the recast time in tenths of a second.</summary>
    public int RecastTenths { get; init; }

    /// <summary>The Range column in yalms; 0 or less for the caster or melee range.</summary>
    public int Range { get; init; }

    /// <summary>The EffectRange column: the radius of the area in yalms, 0 for a single target.</summary>
    public int Radius { get; init; }

    /// <summary>The PrimaryCostType column.</summary>
    public byte CostType { get; init; }

    /// <summary>The PrimaryCostValue column.</summary>
    public int CostValue { get; init; }

    /// <summary>The description as plain text.</summary>
    public string? Description { get; init; }
}

/// <summary>Resolves a BaseParam row id to its name in the client's language, or null.</summary>
internal delegate string? ParameterNames(uint id);

/// <summary>The BaseParam rows a game tooltip names for an item's fixed columns.</summary>
internal static class ItemParameters
{
    /// <summary>Physical Damage.</summary>
    public const uint PhysicalDamage = 12;

    /// <summary>Magic Damage.</summary>
    public const uint MagicDamage = 13;

    /// <summary>Delay.</summary>
    public const uint Delay = 14;

    /// <summary>Block Rate.</summary>
    public const uint BlockRate = 17;

    /// <summary>Block Strength.</summary>
    public const uint BlockStrength = 18;

    /// <summary>Defense.</summary>
    public const uint Defense = 21;

    /// <summary>Magic Defense.</summary>
    public const uint MagicDefense = 24;

    /// <summary>The bonus high quality adds to <paramref name="id"/>, 0 when it adds none.</summary>
    public static int Bonus(ReadOnlySpan<ItemParameter> highQuality, uint id)
    {
        for (var index = 0; index < highQuality.Length; index++)
        {
            if (highQuality[index].Id == id)
            {
                return highQuality[index].Value;
            }
        }

        return 0;
    }
}
