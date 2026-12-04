namespace Glasswork.Game;

/// <summary>
/// Classes and jobs by their row in the game's ClassJob sheet: the icon ids of the game's three emblem sets, each
/// row's role, and colours for roles and jobs drawn from the Look. Pure arithmetic and tables; reading a colour every
/// frame allocates nothing once a Look's colours are worked out.
/// </summary>
public static class Jobs
{
    private const uint PlainIconBase = 62000;
    private const uint FramedIconBase = 62100;
    private const uint GearsetIconBase = 62800;
    private const byte TankJobType = 1;
    private const byte HealerJobType = 2;
    private const byte MeleeJobType = 3;
    private const byte PhysicalRangedJobType = 4;
    private const byte MagicalRangedJobType = 5;
    private const byte BarrierHealerJobType = 6;
    private const byte TankRole = 1;
    private const byte MeleeRole = 2;
    private const byte RangedRole = 3;
    private const byte HealerRole = 4;
    private const uint WarCategory = 30;
    private const uint MagicCategory = 31;
    private const uint LandCategory = 32;
    private const uint HandCategory = 33;

    /// <summary>The game icon id of the emblem of the class or job in <paramref name="classJobRowId"/>, in <paramref name="style"/>: 62000, 62100 or 62800 plus the row id.</summary>
    public static uint IconId(uint classJobRowId, JobIconStyle style = JobIconStyle.Framed) => style switch
    {
        JobIconStyle.Plain => PlainIconBase + classJobRowId,
        JobIconStyle.Gearset => GearsetIconBase + classJobRowId,
        _ => FramedIconBase + classJobRowId,
    };

    /// <summary>
    /// The role of the class or job in <paramref name="classJobRowId"/>, from a table of the rows the game ships today
    /// (1 to 43; a base class takes its job's role), <see cref="JobRole.None"/> for row 0 and for rows beyond them. For a
    /// row the table does not know yet, read its sheet columns into <see cref="RoleFromSheet"/>.
    /// </summary>
    public static JobRole RoleOf(uint classJobRowId) => JobTable.Role(classJobRowId);

    /// <summary>
    /// The role the ClassJob sheet's columns describe, for any row: <paramref name="jobType"/> first (1 tank, 2 and 6
    /// healer, 3 melee, 4 physical ranged, 5 magical ranged), and when it is 0, as it is for most base classes,
    /// <paramref name="role"/> (1 tank, 2 melee, 4 healer, 3 ranged with <paramref name="classJobCategory"/> 30 for
    /// physical and 31 for magical), and when that is 0 too, the category alone (32 gatherer, 33 crafter).
    /// </summary>
    public static JobRole RoleFromSheet(byte jobType, byte role, uint classJobCategory)
    {
        switch (jobType)
        {
            case TankJobType:
                return JobRole.Tank;
            case HealerJobType:
            case BarrierHealerJobType:
                return JobRole.Healer;
            case MeleeJobType:
                return JobRole.Melee;
            case PhysicalRangedJobType:
                return JobRole.PhysicalRanged;
            case MagicalRangedJobType:
                return JobRole.MagicalRanged;
        }

        switch (role)
        {
            case TankRole:
                return JobRole.Tank;
            case MeleeRole:
                return JobRole.Melee;
            case HealerRole:
                return JobRole.Healer;
            case RangedRole:
                return classJobCategory switch
                {
                    WarCategory => JobRole.PhysicalRanged,
                    MagicCategory => JobRole.MagicalRanged,
                    _ => JobRole.None,
                };
        }

        return classJobCategory switch
        {
            LandCategory => JobRole.Gatherer,
            HandCategory => JobRole.Crafter,
            _ => JobRole.None,
        };
    }

    /// <summary>
    /// The colour of <paramref name="role"/> on <paramref name="look"/>: tanks blue, healers green, melee red, physical
    /// ranged orange, magical ranged magenta, crafters violet and gatherers amber, each at a fixed hue with the
    /// saturation and lightness of the Look token nearest it (the link colour for tanks and crafters, success for
    /// healers, destructive for melee and magical ranged, warning for physical ranged and gatherers), so a muted Look
    /// gets muted roles. <see cref="JobRole.None"/> is the secondary label as it shows over the background. Every colour
    /// is then moved lighter on a dark Look or darker on a light one until it holds 3:1 against the background and
    /// against a card on it.
    /// </summary>
    public static Color RoleColor(Look look, JobRole role) => GamePalette.For(look).Role(role);

    /// <summary>
    /// The colour of the class or job in <paramref name="classJobRowId"/> on <paramref name="look"/>: a hue inside its
    /// role's family (up to 34 degrees off it) at one of four lightness steps ten CIE L* units apart around the role's
    /// own, so every job stands apart from its role mates; a base class wears its job's colour, and a row the game does
    /// not ship takes <see cref="JobRole.None"/>'s. It holds 3:1 against the background and a card like
    /// <see cref="RoleColor"/>.
    /// </summary>
    public static Color JobColor(Look look, uint classJobRowId) => GamePalette.For(look).Job(classJobRowId);
}
