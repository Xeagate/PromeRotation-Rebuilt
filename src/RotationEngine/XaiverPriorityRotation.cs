namespace PromeRotation.Rebuilt.Engine;

/// <summary>How a rule is allowed to interact with combat state.</summary>
public enum XaiverCombatRequirement { Any, InCombat, OutOfCombat }

/// <summary>
/// A clean-room, host-neutral priority rule. Status and toggle requirements are
/// evaluated against an immutable snapshot; this type never queries the game client.
/// </summary>
public sealed record XaiverActionRule(
    string Name,
    int Priority,
    uint ActionId,
    string Reason,
    IReadOnlySet<uint>? RequiredPlayerStatuses = null,
    IReadOnlySet<uint>? ForbiddenPlayerStatuses = null,
    IReadOnlySet<uint>? RequiredTargetStatuses = null,
    IReadOnlySet<uint>? ForbiddenTargetStatuses = null,
    IReadOnlyDictionary<string, bool>? RequiredToggles = null,
    XaiverCombatRequirement CombatRequirement = XaiverCombatRequirement.InCombat,
    double? PlayerHpAtOrBelowPercent = null,
    double? TargetHpAtOrBelowPercent = null,
    double? MaximumTargetDistance = null,
    IReadOnlyDictionary<string, double>? MinimumResources = null,
    IReadOnlyDictionary<string, double>? MinimumGauge = null);

public sealed record XaiverRuleTrace(
    string Rule,
    int Priority,
    bool Eligible,
    string Explanation);

public sealed record XaiverRotationEvaluation(
    RotationDecision? Decision,
    IReadOnlyList<XaiverRuleTrace> Trace);

/// <summary>Deterministic, explainable priority evaluator for synthetic or approved snapshots.</summary>
public sealed class XaiverPriorityRotation
{
    private readonly XaiverActionRule[] rules;

    public XaiverPriorityRotation(IEnumerable<XaiverActionRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        this.rules = rules
            .Select((rule, index) => (Rule: rule, Index: index))
            .OrderByDescending(item => item.Rule.Priority)
            .ThenBy(item => item.Index)
            .Select(item => item.Rule)
            .ToArray();

        if (this.rules.Any(rule => rule is null || string.IsNullOrWhiteSpace(rule.Name) || rule.ActionId == 0))
            throw new ArgumentException("Every rule requires a name and a non-zero action ID.", nameof(rules));

        foreach (var rule in this.rules)
            ValidateRule(rule);
    }

    public IReadOnlyList<XaiverActionRule> Rules => Array.AsReadOnly(rules);

    public RotationDecision? Evaluate(RotationContext context) => EvaluateDetailed(context).Decision;

    public XaiverRotationEvaluation EvaluateDetailed(RotationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.Toggles);
        var snapshotErrors = XaiverSnapshotValidator.Validate(context.Snapshot);
        if (snapshotErrors.Count > 0)
        {
            return new XaiverRotationEvaluation(null, Array.AsReadOnly(new[]
            {
                new XaiverRuleTrace("snapshot-validation", int.MaxValue, false,
                    "Invalid snapshot: " + string.Join(" ", snapshotErrors))
            }));
        }

        var trace = new List<XaiverRuleTrace>(rules.Length);
        foreach (var rule in rules)
        {
            var rejection = GetContextRejection(rule, context);
            if (rejection is not null)
            {
                trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, false, rejection));
                continue;
            }

            if (!TryGetAction(context.Snapshot, rule.ActionId, out var action))
            {
                trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, false, "Action is absent from the snapshot."));
                continue;
            }

            if (!action.IsUnlocked)
            {
                trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, false, "Action is not unlocked."));
                continue;
            }

            if (!action.IsUsable || (action.MaximumCharges > 0 && action.Charges == 0))
            {
                trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, false, "Action is not usable or has no remaining charges."));
                continue;
            }

            if (action.CooldownRemainingSeconds > 0)
            {
                trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, false, "Action is on cooldown."));
                continue;
            }

            if (action.IsGlobalCooldown && context.Snapshot.GlobalCooldownRemainingSeconds > 0)
            {
                trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, false, "Global cooldown is not ready."));
                continue;
            }

            trace.Add(new XaiverRuleTrace(rule.Name, rule.Priority, true, "Selected as the highest-priority eligible action."));
            return new XaiverRotationEvaluation(
                new RotationDecision(rule.ActionId, rule.Name, rule.Reason),
                trace.AsReadOnly());
        }

        return new XaiverRotationEvaluation(null, trace.AsReadOnly());
    }

    private static void ValidateRule(XaiverActionRule rule)
    {
        if (!Enum.IsDefined(rule.CombatRequirement))
            throw new ArgumentOutOfRangeException(nameof(rule), "Unknown combat requirement.");
        if (rule.PlayerHpAtOrBelowPercent is { } playerHp && (!double.IsFinite(playerHp) || playerHp < 0 || playerHp > 100))
            throw new ArgumentOutOfRangeException(nameof(rule), "Player HP threshold must be between 0 and 100.");
        if (rule.TargetHpAtOrBelowPercent is { } targetHp && (!double.IsFinite(targetHp) || targetHp < 0 || targetHp > 100))
            throw new ArgumentOutOfRangeException(nameof(rule), "Target HP threshold must be between 0 and 100.");
        if (rule.MaximumTargetDistance is { } distance && (!double.IsFinite(distance) || distance < 0))
            throw new ArgumentOutOfRangeException(nameof(rule), "Maximum target distance must be finite and non-negative.");
        ValidateMinimumMap(rule.MinimumResources, "resource");
        ValidateMinimumMap(rule.MinimumGauge, "gauge");
        if (rule.RequiredPlayerStatuses?.Contains(0) == true ||
            rule.ForbiddenPlayerStatuses?.Contains(0) == true ||
            rule.RequiredTargetStatuses?.Contains(0) == true ||
            rule.ForbiddenTargetStatuses?.Contains(0) == true)
            throw new ArgumentException("Status requirements cannot contain status ID zero.", nameof(rule));
    }

    private static void ValidateMinimumMap(IReadOnlyDictionary<string, double>? values, string label)
    {
        if (values is null)
            return;
        if (values.Any(pair => string.IsNullOrWhiteSpace(pair.Key) || !double.IsFinite(pair.Value) || pair.Value < 0))
            throw new ArgumentException($"Minimum {label} requirements must have names and finite non-negative values.", nameof(values));
    }

    private static bool TryGetAction(
        CombatSnapshot snapshot,
        uint actionId,
        out ActionSnapshot action)
    {
        if (snapshot.Actions.TryGetValue(actionId, out var found))
        {
            action = found;
            return true;
        }

        action = null!;
        return false;
    }

    private static bool MeetsMinimums(
        IReadOnlyDictionary<string, double>? actual,
        IReadOnlyDictionary<string, double>? minimums)
    {
        if (minimums is null)
            return true;
        if (actual is null)
            return false;

        return minimums.All(pair =>
            actual.TryGetValue(pair.Key, out var value) && value >= pair.Value);
    }

    private static string? GetContextRejection(XaiverActionRule rule, RotationContext context)
    {
        var snapshot = context.Snapshot;
        if (rule.CombatRequirement == XaiverCombatRequirement.InCombat && !snapshot.InCombat)
            return "Rule requires combat.";
        if (rule.CombatRequirement == XaiverCombatRequirement.OutOfCombat && snapshot.InCombat)
            return "Rule requires the player to be out of combat.";

        if (rule.RequiredPlayerStatuses?.Any(status => !snapshot.PlayerStatuses.Contains(status)) == true)
            return "A required player status is missing.";
        if (rule.ForbiddenPlayerStatuses?.Any(snapshot.PlayerStatuses.Contains) == true)
            return "A forbidden player status is present.";
        if (rule.RequiredTargetStatuses?.Any(status => !snapshot.TargetStatuses.Contains(status)) == true)
            return "A required target status is missing.";
        if (rule.ForbiddenTargetStatuses?.Any(snapshot.TargetStatuses.Contains) == true)
            return "A forbidden target status is present.";

        if (rule.PlayerHpAtOrBelowPercent is { } playerHpLimit &&
            (snapshot.PlayerHpPercent is not { } playerHp || playerHp > playerHpLimit))
            return "Player HP threshold is not met.";
        if (rule.TargetHpAtOrBelowPercent is { } targetHpLimit &&
            (snapshot.TargetHpPercent is not { } targetHp || targetHp > targetHpLimit))
            return "Target HP threshold is not met.";
        if (rule.MaximumTargetDistance is { } maxDistance &&
            (snapshot.TargetDistance is not { } distance || distance > maxDistance))
            return "Target is outside the required range.";

        if (!MeetsMinimums(snapshot.Resources, rule.MinimumResources))
            return "A required resource threshold is not met.";
        if (!MeetsMinimums(snapshot.Gauge, rule.MinimumGauge))
            return "A required gauge threshold is not met.";

        if (rule.RequiredToggles is not null)
        {
            foreach (var (key, expected) in rule.RequiredToggles)
            {
                if (!context.Toggles.TryGetValue(key, out var actual) || actual != expected)
                    return $"Toggle '{key}' does not match the required value.";
            }
        }

        return null;
    }
}
