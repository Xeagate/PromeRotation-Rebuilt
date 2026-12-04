namespace Glasswork.Game;

/// <summary>What a class or job does in a party, or its discipline outside combat, as <see cref="Jobs.RoleOf"/> reads it.</summary>
public enum JobRole
{
    /// <summary>No role: the adventurer row, an empty row, or a row the game does not ship yet.</summary>
    None = 0,

    /// <summary>Tanks: Gladiator, Marauder and their jobs, Dark Knight, Gunbreaker.</summary>
    Tank = 1,

    /// <summary>Healers: Conjurer and its job, Scholar, Astrologian, Sage.</summary>
    Healer = 2,

    /// <summary>Melee damage: Pugilist, Lancer, Rogue and their jobs, Samurai, Reaper, Viper, Beastmaster.</summary>
    Melee = 3,

    /// <summary>Physical ranged damage: Archer and its job, Machinist, Dancer.</summary>
    PhysicalRanged = 4,

    /// <summary>Magical ranged damage: Thaumaturge, Arcanist and their jobs, Red Mage, Blue Mage, Pictomancer.</summary>
    MagicalRanged = 5,

    /// <summary>Disciples of the Hand: the eight crafting classes.</summary>
    Crafter = 6,

    /// <summary>Disciples of the Land: Miner, Botanist, Fisher.</summary>
    Gatherer = 7,
}
