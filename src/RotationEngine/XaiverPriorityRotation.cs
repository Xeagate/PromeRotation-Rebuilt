namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// A clean-room, host-neutral priority rule. Status and toggle requirements are
/// evaluated against an immutable snapshot; this type never queries the game client.
/// </summary>
public enum XaiverCombatRequirement { Any, InCombat, OutOfCombat }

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
    XaiverCombatRequirement CombatRequirement = XaiverCombatRequirement.InCombat);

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

        if (this.rules.Any(rule => string.IsNullOrWhiteSpace(rule.Name) || rule.ActionId == 0))
            throw new ArgumentException("Every rule requires a name and a non-zero action ID.", nameof(rules));
    }

    public IReadOnlyList<XaiverActionRule> Rules => Array.AsReadOnly(rules);

    public RotationDecision? Evaluate(RotationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (XaiverSnapshotValidator.Validate(context.Snapshot).Count > 0)
            return null;

        foreach (var rule in rules)
        {
            if (!MatchesContext(rule, context))
                continue;

            if (!context.Snapshot.Actions.TryGetValue(rule.ActionId, out var action) ||
                !action.IsUnlocked || !action.IsUsable || action.CooldownRemainingSeconds > 0)
                continue;

            if (action.IsGlobalCooldown && context.Snapshot.GlobalCooldownRemainingSeconds > 0)
                continue;

            return new RotationDecision(rule.ActionId, rule.Name, rule.Reason);
        }

        return null;
    }

    private static bool MatchesContext(XaiverActionRule rule, RotationContext context)
    {
        var snapshot = context.Snapshot;
        if (rule.CombatRequirement == XaiverCombatRequirement.InCombat && !snapshot.InCombat ||
            rule.CombatRequirement == XaiverCombatRequirement.OutOfCombat && snapshot.InCombat)
            return false;

        if (rule.RequiredPlayerStatuses?.Any(status => !snapshot.PlayerStatuses.Contains(status)) == true ||
            rule.ForbiddenPlayerStatuses?.Any(snapshot.PlayerStatuses.Contains) == true ||
            rule.RequiredTargetStatuses?.Any(status => !snapshot.TargetStatuses.Contains(status)) == true ||
            rule.ForbiddenTargetStatuses?.Any(snapshot.TargetStatuses.Contains) == true)
            return false;

        return rule.RequiredToggles?.All(pair =>
            context.Toggles.TryGetValue(pair.Key, out var enabled) && enabled == pair.Value) ?? true;
    }
}
