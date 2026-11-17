namespace PromeRotation.Rebuilt.Engine;

public sealed record ResolverTraceEntry(
    string Resolver,
    int Priority,
    bool Matched,
    bool Accepted,
    uint ProposedActionId,
    string Reason);

public sealed record RotationEvaluation(
    RotationDecision Decision,
    IReadOnlyList<ResolverTraceEntry> Trace);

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

    public RotationDecision Evaluate(RotationContext context) => EvaluateDetailed(context).Decision;

    public RotationEvaluation EvaluateDetailed(RotationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.Snapshot);
        ArgumentNullException.ThrowIfNull(context.Toggles);

        var snapshotErrors = XaiverSnapshotValidator.Validate(context.Snapshot);
        if (snapshotErrors.Count > 0)
        {
            var reason = "Rejected invalid combat snapshot: " + string.Join(" ", snapshotErrors);
            return new RotationEvaluation(
                new RotationDecision(0, "Pipeline", reason, DecisionKind.NoAction),
                Array.AsReadOnly(new[]
                {
                    new ResolverTraceEntry("snapshot-validation", int.MaxValue, false, false, 0, reason)
                }));
        }

        var trace = new List<ResolverTraceEntry>();
        foreach (var resolver in _resolvers)
        {
            if (!resolver.TryResolve(context, out var proposed))
            {
                trace.Add(new ResolverTraceEntry(resolver.Name, resolver.Priority, false, false,
                    proposed.ActionId, proposed.Reason));
                continue;
            }

            var valid = true;
            var reason = proposed.Reason;
            if (proposed.Kind == DecisionKind.UseAction &&
                !XaiverActionReadiness.TryGetRejection(context.Snapshot, proposed.ActionId, out var rejection))
            {
                valid = false;
                reason = "Rejected: " + rejection;
            }

            trace.Add(new ResolverTraceEntry(resolver.Name, resolver.Priority, true, valid,
                proposed.ActionId, reason));
            if (!valid) continue;

            var decision = proposed with { Resolver = resolver.Name };
            return new RotationEvaluation(decision, trace.AsReadOnly());
        }

        return new RotationEvaluation(
            new RotationDecision(0, "Pipeline", "No resolver produced a valid action.", DecisionKind.NoAction),
            trace.AsReadOnly());
    }
}
