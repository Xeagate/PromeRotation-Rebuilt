namespace PromeRotation.Rebuilt.Engine.Resolvers;

/// <summary>Example resolver used by smoke tests; production job logic is authored separately.</summary>
public sealed class UsableActionResolver(
    string name, int priority, uint actionId, string reason,
    Func<RotationContext, bool>? condition = null) : IResolver
{
    public string Name { get; } = name;
    public int Priority { get; } = priority;

    public bool TryResolve(RotationContext context, out RotationDecision decision)
    {
        if ((condition?.Invoke(context) ?? true) &&
            context.Snapshot.Actions.TryGetValue(actionId, out var action) &&
            action.IsUnlocked && action.IsUsable && action.CooldownRemainingSeconds <= 0)
        {
            decision = new RotationDecision(actionId, Name, reason);
            return true;
        }
        decision = new RotationDecision(0, Name, "Conditions not met.", DecisionKind.NoAction);
        return false;
    }
}
