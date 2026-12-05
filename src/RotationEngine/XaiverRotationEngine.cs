namespace XaiverRotation.Engine;

public enum XaiverPveAdapterKind { Tank, Healer, Melee, Ranged, Machinist, Caster }

/// <summary>Native PvE binding information. The host validates rows and decides whether actions can be submitted.</summary>
public sealed record XaiverPveJobRules(uint JobRow, string Code, XaiverPveAdapterKind Adapter, uint BaseJobRow,
    IReadOnlyList<string> ActionNames, XaiverTankJob? TankJob)
{
    public string StarterAction => ActionNames[0];
}

/// <summary>Single job lookup for Xaiver's native PvE and offline PvP rules; neither mode can fall back to the other.</summary>
public static partial class XaiverRotationEngine
{
    private sealed record JobRotation(XaiverPveJobRules Pve, XaiverPvpPractice.JobRules OfflinePvp);

    private static readonly IReadOnlyDictionary<uint, JobRotation> Jobs = new JobRotation[]
    {
        BuildPLDRotation(),
        BuildWARRotation(),
        BuildDRKRotation(),
        BuildGNBRotation(),
        BuildWHMRotation(),
        BuildSCHRotation(),
        BuildASTRotation(),
        BuildSGERotation(),
        BuildMNKRotation(),
        BuildDRGRotation(),
        BuildNINRotation(),
        BuildSAMRotation(),
        BuildRPRRotation(),
        BuildVPRRotation(),
        BuildBRDRotation(),
        BuildMCHRotation(),
        BuildDNCRotation(),
        BuildBLMRotation(),
        BuildSMNRotation(),
        BuildRDMRotation(),
        BuildPCTRotation(),
    }.ToDictionary(job => job.Pve.JobRow);

    private static JobRotation Job(uint row, string code, XaiverPveAdapterKind adapter, uint baseRow, string[] actionNames,
        XaiverPvpPractice.JobRules offlinePvp, XaiverTankJob? tank = null) =>
        new(new(row, code, adapter, baseRow, Array.AsReadOnly(actionNames), tank), offlinePvp);

    public static XaiverPveJobRules? FindPve(uint jobRow) => Jobs.GetValueOrDefault(jobRow)?.Pve;

    internal static XaiverPvpPractice.JobRules? FindOfflinePvp(uint jobRow) => Jobs.GetValueOrDefault(jobRow)?.OfflinePvp;

    public static XaiverPvpPractice CreateOfflinePvp(uint jobRow, XaiverPvpExercise exercise) => new(jobRow, exercise);

    public static XaiverPracticeBackend? ResolvePractice(uint jobRow, XaiverPracticeRules rules) => rules switch
    {
        XaiverPracticeRules.Pve when FindPve(jobRow)?.Adapter == XaiverPveAdapterKind.Machinist =>
            XaiverPracticeBackend.PveMachinistFixture,
        XaiverPracticeRules.Pve when FindPve(jobRow) is not null && XaiverRoleLab.CanSimulate(XaiverRoleLab.Find(jobRow)) =>
            XaiverPracticeBackend.PveRoleFixture,
        XaiverPracticeRules.Pvp when FindOfflinePvp(jobRow) is not null =>
            XaiverPracticeBackend.PvpScenarios,
        _ => null
    };
}
