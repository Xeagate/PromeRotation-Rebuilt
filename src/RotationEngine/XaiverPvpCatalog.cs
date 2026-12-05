namespace PromeRotation.Rebuilt.Engine;

public enum XaiverPvpRole { Tank, Healer, Melee, PhysicalRanged, MagicalRanged }
public enum XaiverPvpReadiness { OutsidePvp, UnsupportedJob, ReferenceOnly }

public sealed record XaiverPvpJobProfile(uint JobRow, string Code, XaiverPvpRole Role, string GuideUrl);
public readonly record struct XaiverPvpInspection(XaiverPvpReadiness Readiness, XaiverPvpJobProfile? Profile);

/// <summary>
/// Evidence for display only. Set either verified field only for a pinned mapping, never by assuming a category's bits.
/// </summary>
public readonly record struct XaiverPvpActionEvidence(uint ActionRow, bool IsPvp, bool IsPlayerAction,
    uint ActionJobRow, bool VerifiedJobCategoryMatch = false, XaiverPvpRole? VerifiedSharedRole = null);

/// <summary>Public job references only. This catalog cannot select targets, suggest actions, or run a rotation.</summary>
public static class XaiverPvpCatalog
{
    public const string OfficialGuide = "https://na.finalfantasyxiv.com/jobguide/pvp/";

    public static IReadOnlyList<XaiverPvpJobProfile> Jobs { get; } = Array.AsReadOnly<XaiverPvpJobProfile>(
    [
        Job(19, "PLD", XaiverPvpRole.Tank, "paladin"),
        Job(21, "WAR", XaiverPvpRole.Tank, "warrior"),
        Job(32, "DRK", XaiverPvpRole.Tank, "darkknight"),
        Job(37, "GNB", XaiverPvpRole.Tank, "gunbreaker"),
        Job(24, "WHM", XaiverPvpRole.Healer, "whitemage"),
        Job(28, "SCH", XaiverPvpRole.Healer, "scholar"),
        Job(33, "AST", XaiverPvpRole.Healer, "astrologian"),
        Job(40, "SGE", XaiverPvpRole.Healer, "sage"),
        Job(20, "MNK", XaiverPvpRole.Melee, "monk"),
        Job(22, "DRG", XaiverPvpRole.Melee, "dragoon"),
        Job(30, "NIN", XaiverPvpRole.Melee, "ninja"),
        Job(34, "SAM", XaiverPvpRole.Melee, "samurai"),
        Job(39, "RPR", XaiverPvpRole.Melee, "reaper"),
        Job(41, "VPR", XaiverPvpRole.Melee, "viper"),
        Job(23, "BRD", XaiverPvpRole.PhysicalRanged, "bard"),
        Job(31, "MCH", XaiverPvpRole.PhysicalRanged, "machinist"),
        Job(38, "DNC", XaiverPvpRole.PhysicalRanged, "dancer"),
        Job(25, "BLM", XaiverPvpRole.MagicalRanged, "blackmage"),
        Job(27, "SMN", XaiverPvpRole.MagicalRanged, "summoner"),
        Job(35, "RDM", XaiverPvpRole.MagicalRanged, "redmage"),
        Job(42, "PCT", XaiverPvpRole.MagicalRanged, "pictomancer"),
    ]);

    public static XaiverPvpJobProfile? Find(uint jobRow) => Jobs.FirstOrDefault(job => job.JobRow == jobRow);

    public static XaiverPvpInspection Inspect(uint jobRow, bool inPvp)
    {
        var profile = Find(jobRow);
        var readiness = !inPvp ? XaiverPvpReadiness.OutsidePvp :
            profile is null ? XaiverPvpReadiness.UnsupportedJob : XaiverPvpReadiness.ReferenceOnly;
        return new(readiness, profile);
    }

    public static bool AllowsAction(uint jobRow, XaiverPvpActionEvidence action)
    {
        if (action.ActionRow == 0 || !action.IsPvp || Find(jobRow) is not { } profile)
            return false;
        // Never let a category match override a different job explicitly set on the row.
        if (action.ActionJobRow != 0)
            return action.IsPlayerAction && action.ActionJobRow == profile.JobRow;
        return (action.IsPlayerAction && action.VerifiedJobCategoryMatch) ||
               action.VerifiedSharedRole == profile.Role;
    }

    private static XaiverPvpJobProfile Job(uint row, string code, XaiverPvpRole role, string slug)
        => new(row, code, role, $"https://na.finalfantasyxiv.com/jobguide/{slug}/#pvp");
}
