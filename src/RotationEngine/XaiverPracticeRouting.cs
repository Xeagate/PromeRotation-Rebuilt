namespace XaiverRotation.Engine;

public enum XaiverPracticeRules { Pve, Pvp }
public enum XaiverPracticeBackend { PveRoleFixture, PveMachinistFixture, PvpScenarios }

/// <summary>Study modes only. Routes are chosen explicitly and never fall back to another ruleset.</summary>
public static class XaiverPracticeRouting
{
    public static XaiverPracticeBackend? Resolve(uint jobRow, XaiverPracticeRules rules) =>
        XaiverRotationEngine.ResolvePractice(jobRow, rules);

    public static XaiverRoleLabResult EvaluatePve(uint jobRow, XaiverPracticeRules rules, XaiverRoleLabInput input) =>
        Resolve(jobRow, rules) == XaiverPracticeBackend.PveRoleFixture
            ? XaiverRoleLab.EvaluateJob(jobRow, input)
            : throw new ArgumentOutOfRangeException(nameof(rules), "Not a PvE role fixture.");

    public static XaiverPvpPractice CreatePvp(uint jobRow, XaiverPracticeRules rules, XaiverPvpExercise exercise) =>
        Resolve(jobRow, rules) == XaiverPracticeBackend.PvpScenarios
            ? XaiverRotationEngine.CreateOfflinePvp(jobRow, exercise)
            : throw new ArgumentOutOfRangeException(nameof(rules), "Not a PvP practice scenario.");
}
