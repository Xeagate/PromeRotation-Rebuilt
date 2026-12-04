namespace Glasswork.Game;

/// <summary>An item's rarity: the values of the Item sheet's Rarity column, which colour the item's name.</summary>
public enum ItemRarity
{
    /// <summary>Common items, named in white.</summary>
    Common = 1,

    /// <summary>Uncommon items, named in green.</summary>
    Uncommon = 2,

    /// <summary>Rare items, named in blue.</summary>
    Rare = 3,

    /// <summary>Relic items, named in purple.</summary>
    Relic = 4,

    /// <summary>Aetherial items, named in pink.</summary>
    Aetherial = 7,
}
