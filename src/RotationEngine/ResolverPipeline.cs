namespace PromeRotation.Rebuilt.Engine;

public sealed class ResolverPipeline
{
    private readonly IReadOnlyList<IResolver> _resolvers;

    public ResolverPipeline(IEnumerable<IResolver> resolvers)
    {
        ArgumentNullException.ThrowIfNull(resolvers);
        _resolvers = resolvers.OrderByDescending(x => x.Priority)
            .ThenBy(x => x.Name, StringComparer.Ordinal).ToArray();
        if (_resolvers.Any(x => string.IsNullOrWhiteSpace(x.Name)))
            throw new ArgumentException("Every resolver must have a non-empty name.", nameof(resolvers));
    }

    public RotationDecision Evaluate(RotationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        foreach (var resolver in _resolvers)
        {
            if (!resolver.TryResolve(context, out var decision)) continue;
            if (decision.Kind == DecisionKind.UseAction &&
                (!context.Snapshot.Actions.TryGetValue(decision.ActionId, out var action) ||
                 !action.IsUnlocked || !action.IsUsable))
                continue;
            return decision with { Resolver = resolver.Name };
        }
        return new RotationDecision(0, "Pipeline", "No resolver produced a valid action.", DecisionKind.NoAction);
    }
}
