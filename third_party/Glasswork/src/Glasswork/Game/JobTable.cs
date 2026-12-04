namespace Glasswork.Game;

/// <summary>
/// The ClassJob rows the game ships today (0 to 43, read from the sheet on 2026-10-24): each row's role, the row whose
/// colour it wears (a base class wears its job's), and each job's place in its role's colour family.
/// </summary>
internal static class JobTable
{
    /// <summary>The Look token a role family takes its saturation and lightness from.</summary>
    public enum Token
    {
        /// <summary><see cref="Look.Link"/>.</summary>
        Link = 0,

        /// <summary><see cref="Look.Success"/>.</summary>
        Success = 1,

        /// <summary><see cref="Look.Destructive"/>.</summary>
        Destructive = 2,

        /// <summary><see cref="Look.Warning"/>.</summary>
        Warning = 3,
    }

    private static readonly JobRole[] Roles =
    [
        JobRole.None,
        JobRole.Tank, JobRole.Melee, JobRole.Tank, JobRole.Melee, JobRole.PhysicalRanged, JobRole.Healer, JobRole.MagicalRanged,
        JobRole.Crafter, JobRole.Crafter, JobRole.Crafter, JobRole.Crafter, JobRole.Crafter, JobRole.Crafter, JobRole.Crafter, JobRole.Crafter,
        JobRole.Gatherer, JobRole.Gatherer, JobRole.Gatherer,
        JobRole.Tank, JobRole.Melee, JobRole.Tank, JobRole.Melee, JobRole.PhysicalRanged, JobRole.Healer, JobRole.MagicalRanged,
        JobRole.MagicalRanged, JobRole.MagicalRanged, JobRole.Healer, JobRole.Melee, JobRole.Melee, JobRole.PhysicalRanged,
        JobRole.Tank, JobRole.Healer, JobRole.Melee, JobRole.MagicalRanged, JobRole.MagicalRanged, JobRole.Tank, JobRole.PhysicalRanged,
        JobRole.Melee, JobRole.Healer, JobRole.Melee, JobRole.MagicalRanged, JobRole.Melee,
    ];

    // Gladiator to Paladin, Pugilist to Monk, Marauder to Warrior, Lancer to Dragoon, Archer to Bard, Conjurer to White
    // Mage, Thaumaturge to Black Mage, Arcanist to Summoner, Rogue to Ninja; every other row wears its own colour.
    private static readonly byte[] ColourRows =
    [
        0, 19, 20, 21, 22, 23, 24, 25, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 27, 27, 28, 30,
        30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43,
    ];

    private static readonly JobSlot[] Slots =
    [
        default,
        default, default, default, default, default, default, default,
        new(0, 1), new(-24, 3), new(-2, 0), new(-24, 1), new(2, 2), new(24, 3), new(24, 2), new(24, 0),
        new(0, 1), new(8, 3), new(-8, 0),
        new(-22, 3), new(16, 3), new(0, 1), new(0, 2), new(8, 3), new(-8, 3), new(0, 1),
        default, new(-14, 3), new(0, 1), default, new(-16, 2), new(0, 1),
        new(20, 3), new(34, 0), new(0, 1), new(22, 3), new(-22, 1), new(-18, 0), new(-8, 3),
        new(-16, 0), new(34, 3), new(16, 1), new(22, 1), new(-2, 3),
    ];

    /// <summary>How many rows the table holds.</summary>
    public static int Count => Roles.Length;

    /// <summary>The role of <paramref name="row"/>, <see cref="JobRole.None"/> past the table.</summary>
    public static JobRole Role(uint row) => row < (uint)Roles.Length ? Roles[row] : JobRole.None;

    /// <summary>The row whose colour <paramref name="row"/> wears: its job's for a base class, its own otherwise, 0 past the table.</summary>
    public static uint ColourRow(uint row) => row < (uint)ColourRows.Length ? ColourRows[row] : 0u;

    /// <summary>The place of <paramref name="row"/> in its role's colour family; meaningful for rows that wear their own colour.</summary>
    public static JobSlot Slot(uint row) => row < (uint)Slots.Length ? Slots[row] : default;

    /// <summary>
    /// The hue a role's family centres on, in degrees, and the token it takes its saturation and lightness from: tanks
    /// blue from the link colour, healers green from success, melee red from destructive, physical ranged orange from
    /// warning, magical ranged magenta from destructive, crafters violet from the link colour, gatherers amber from
    /// warning.
    /// </summary>
    public static (float Hue, Token Token) Family(JobRole role, ColorVision vision) => vision == ColorVision.Typical ? Family(role) : SafeFamily(role);

    public static (float Hue, Token Token) Family(JobRole role) => role switch
    {
        JobRole.Tank => (220f, Token.Link),
        JobRole.Healer => (128f, Token.Success),
        JobRole.Melee => (2f, Token.Destructive),
        JobRole.PhysicalRanged => (22f, Token.Warning),
        JobRole.MagicalRanged => (308f, Token.Destructive),
        JobRole.Crafter => (266f, Token.Link),
        JobRole.Gatherer => (46f, Token.Warning),
        _ => (0f, Token.Link),
    };

    /// <summary>
    /// The families for a colour vision other than the typical one, centred on the Okabe-Ito hues so the roles stay
    /// apart without telling red from green: tanks blue, healers bluish green, melee vermillion, physical ranged orange,
    /// magical ranged reddish purple, crafters violet and gatherers yellow.
    /// </summary>
    private static (float Hue, Token Token) SafeFamily(JobRole role) => role switch
    {
        JobRole.Tank => (205f, Token.Link),
        JobRole.Healer => (165f, Token.Success),
        JobRole.Melee => (23f, Token.Destructive),
        JobRole.PhysicalRanged => (42f, Token.Warning),
        JobRole.MagicalRanged => (327f, Token.Destructive),
        JobRole.Crafter => (266f, Token.Link),
        JobRole.Gatherer => (56f, Token.Warning),
        _ => (0f, Token.Link),
    };

    /// <summary>A job's place in its family: degrees off the family's hue, and a lightness level from 0 (nearest the background) to 3 (furthest).</summary>
    /// <param name="HueOffset">Degrees added to the family's hue.</param>
    /// <param name="Level">The step on the family's lightness ladder.</param>
    public readonly record struct JobSlot(sbyte HueOffset, byte Level);
}
