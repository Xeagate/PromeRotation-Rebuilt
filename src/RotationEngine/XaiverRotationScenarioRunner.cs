namespace XaiverRotation.Engine;

/// <summary>Independently authored profile plus mandatory synthetic regression cases.</summary>
public sealed record XaiverRotationProfile(
    string Job,
    string Name,
    string Version,
    XaiverPriorityRotation Rotation,
    IReadOnlyList<XaiverRotationScenario> RegressionScenarios);

/// <summary>Declarative regression case for a clean-room rotation profile.</summary>
public sealed record XaiverRotationScenario(
    string Name,
    CombatSnapshot Snapshot,
    IReadOnlyDictionary<string, bool> Toggles,
    uint? ExpectedActionId);

public sealed record XaiverScenarioResult(
    string Name,
    bool Passed,
    uint? ExpectedActionId,
    uint? ActualActionId,
    XaiverRotationEvaluation Evaluation,
    string Message);

/// <summary>Runs deterministic profile scenarios without a game client or live action submission.</summary>
public static class XaiverRotationScenarioRunner
{
    public static XaiverScenarioResult Run(
        XaiverPriorityRotation rotation,
        XaiverRotationScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(rotation);
        ArgumentNullException.ThrowIfNull(scenario);
        if (string.IsNullOrWhiteSpace(scenario.Name))
            throw new ArgumentException("Scenario name is required.", nameof(scenario));
        ArgumentNullException.ThrowIfNull(scenario.Snapshot);
        ArgumentNullException.ThrowIfNull(scenario.Toggles);

        var evaluation = rotation.EvaluateDetailed(new RotationContext(scenario.Snapshot, scenario.Toggles));
        var actual = evaluation.Decision?.ActionId;
        var invalidSnapshot = evaluation.Trace is [{ Rule: "snapshot-validation", Eligible: false }] &&
            XaiverSnapshotValidator.Validate(scenario.Snapshot).Count > 0;
        var passed = !invalidSnapshot && actual == scenario.ExpectedActionId;
        return new XaiverScenarioResult(
            scenario.Name,
            passed,
            scenario.ExpectedActionId,
            actual,
            evaluation,
            invalidSnapshot ? evaluation.Trace[0].Explanation :
                passed ? "Expected action matched." : "Expected and actual action IDs differ.");
    }

    public static IReadOnlyList<XaiverScenarioResult> RunAll(
        XaiverPriorityRotation rotation,
        IEnumerable<XaiverRotationScenario> scenarios)
    {
        ArgumentNullException.ThrowIfNull(rotation);
        ArgumentNullException.ThrowIfNull(scenarios);
        return Array.AsReadOnly(scenarios.Select(scenario => Run(rotation, scenario)).ToArray());
    }
}
