namespace XaiverRotation.Engine;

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
        var entries = resolvers.ToArray();
        if (entries.Any(x => x is null || string.IsNullOrWhiteSpace(x.Name)))
            throw new ArgumentException("Every resolver must be non-null and have a non-empty name.", nameof(resolvers));
        _resolvers = entries.OrderByDescending(x => x.Priority)
            .ThenBy(x => x.Name, StringComparer.Ordinal).ToArray();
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
            var matched = resolver.TryResolve(context, out var proposed);
            if (proposed is null || !matched)
            {
                trace.Add(new ResolverTraceEntry(resolver.Name, resolver.Priority, matched, false,
                    proposed?.ActionId ?? 0, proposed?.Reason ?? (matched ? "Resolver returned no decision." : "Resolver did not match.")));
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
