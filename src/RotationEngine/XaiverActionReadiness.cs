namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Shared readiness guard for immutable combat snapshots. It is deliberately
/// host-neutral and never queries live game state.
/// </summary>
public static class XaiverActionReadiness
{
    public static bool IsReady(CombatSnapshot snapshot, uint actionId) =>
        TryGetRejection(snapshot, actionId, out _);

    public static bool TryGetRejection(CombatSnapshot snapshot, uint actionId, out string reason)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (actionId == 0)
            return Reject("Action ID must be non-zero.", out reason);
        if (snapshot.Actions is null || !snapshot.Actions.TryGetValue(actionId, out var action) || action is null)
            return Reject("Action is absent from the snapshot.", out reason);
        if (action.ActionId != actionId)
            return Reject("Action snapshot ID does not match the requested action.", out reason);
        if (!action.IsUnlocked)
            return Reject("Action is not unlocked.", out reason);
        if (!action.IsUsable)
            return Reject("Action is not usable.", out reason);
        if (action.MaximumCharges < 0 || action.Charges < 0 || action.Charges > action.MaximumCharges)
            return Reject("Action charge state is invalid.", out reason);
        if (action.MaximumCharges > 0 && action.Charges == 0)
            return Reject("Action has no remaining charges.", out reason);
        if (!double.IsFinite(action.CooldownRemainingSeconds) || action.CooldownRemainingSeconds < 0)
            return Reject("Action cooldown value is invalid.", out reason);
        if (action.CooldownRemainingSeconds > 0)
            return Reject("Action is on cooldown.", out reason);
        if (!double.IsFinite(snapshot.GlobalCooldownRemainingSeconds) ||
            snapshot.GlobalCooldownRemainingSeconds < 0)
            return Reject("Global cooldown value is invalid.", out reason);
        if (action.IsGlobalCooldown && snapshot.GlobalCooldownRemainingSeconds > 0)
            return Reject("Global cooldown is not ready.", out reason);

        reason = string.Empty;
        return true;
    }

    private static bool Reject(string message, out string reason)
    {
        reason = message;
        return false;
    }
}
