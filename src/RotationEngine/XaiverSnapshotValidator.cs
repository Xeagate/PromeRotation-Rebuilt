namespace PromeRotation.Rebuilt.Engine;

/// <summary>Validates host-neutral snapshots before any rotation logic consumes them.</summary>
public static class XaiverSnapshotValidator
{
    public static IReadOnlyList<string> Validate(CombatSnapshot? snapshot)
    {
        var errors = new List<string>();
        if (snapshot is null)
        {
            errors.Add("Snapshot is required.");
            return errors.AsReadOnly();
        }

        if (snapshot.CapturedAt == default)
            errors.Add("CapturedAt must be a valid timestamp.");
        if (string.IsNullOrWhiteSpace(snapshot.Job))
            errors.Add("Job abbreviation is required.");
        if (!double.IsFinite(snapshot.GlobalCooldownRemainingSeconds) ||
            snapshot.GlobalCooldownRemainingSeconds < 0)
            errors.Add("Global cooldown remaining time must be finite and non-negative.");

        if (snapshot.Actions is null)
            errors.Add("Action snapshot collection is required.");
        else
        {
            foreach (var (key, action) in snapshot.Actions)
            {
                if (action is null)
                {
                    errors.Add($"Action entry {key} is null.");
                    continue;
                }

                if (key == 0 || action.ActionId == 0 || key != action.ActionId)
                    errors.Add($"Action entry key {key} does not match a non-zero action ID.");
                if (!double.IsFinite(action.CooldownRemainingSeconds) || action.CooldownRemainingSeconds < 0)
                    errors.Add($"Action {key} has invalid cooldown remaining time.");
                if (action.MaximumCharges < 0 || action.Charges < 0 || action.Charges > action.MaximumCharges)
                    errors.Add($"Action {key} has invalid charge counts.");
            }
        }

        if (snapshot.PlayerStatuses is null || snapshot.PlayerStatuses.Contains(0))
            errors.Add("Player statuses must be present and cannot contain status ID zero.");
        if (snapshot.TargetStatuses is null || snapshot.TargetStatuses.Contains(0))
            errors.Add("Target statuses must be present and cannot contain status ID zero.");

        ValidatePercent(snapshot.PlayerHpPercent, "Player HP", errors);
        ValidatePercent(snapshot.TargetHpPercent, "Target HP", errors);
        if (snapshot.TargetDistance is { } distance && (!double.IsFinite(distance) || distance < 0))
            errors.Add("Target distance must be finite and non-negative.");

        ValidateNumericMap(snapshot.Resources, "Resource", errors);
        ValidateNumericMap(snapshot.Gauge, "Gauge", errors);

        return errors.AsReadOnly();
    }

    private static void ValidatePercent(double? value, string label, ICollection<string> errors)
    {
        if (value is { } percent && (!double.IsFinite(percent) || percent < 0 || percent > 100))
            errors.Add($"{label} percentage must be finite and between 0 and 100.");
    }

    private static void ValidateNumericMap(
        IReadOnlyDictionary<string, double>? values,
        string label,
        ICollection<string> errors)
    {
        if (values is null)
            return;

        foreach (var (key, value) in values)
        {
            if (string.IsNullOrWhiteSpace(key) || !double.IsFinite(value) || value < 0)
                errors.Add($"{label} '{key}' must have a name and a finite non-negative value.");
        }
    }
}
