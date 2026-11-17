namespace PromeRotation.Rebuilt.Simulation;

public enum TimelineEffectKind
{
    UseAction,
    ApplyStatus,
    SetGlobalCooldown
}

/// <summary>
/// Explicitly maps a timeline event to a synthetic simulation effect.
/// Timeline categories never imply effects on their own.
/// </summary>
public sealed record TimelineEffectBinding(
    string EventId,
    TimelineEffectKind Effect,
    uint TargetId = 0,
    int Stacks = 1);

public sealed record SimulationStateView(
    DateTimeOffset At,
    IReadOnlyDictionary<uint, int> ActionCharges,
    IReadOnlyDictionary<uint, int> StatusStacks,
    DateTimeOffset? GlobalCooldownReadyAt,
    bool IsGlobalCooldownReady);

public sealed record TimelineSimulationTrace(
    TimelineOccurrence Occurrence,
    string Outcome,
    SimulationStateView Before,
    SimulationStateView After);

public sealed record TimelineSimulationResult(
    string ScenarioTitle,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    int AppliedEffects,
    int RejectedEffects,
    SimulationStateView FinalState,
    IReadOnlyList<TimelineSimulationTrace> Trace);

/// <summary>
/// Runs an explicitly bound timeline against a deterministic offline simulation engine.
/// It does not infer effects from labels/categories or connect to a game host.
/// </summary>
public static class TimelineSimulationOrchestrator
{
    public static TimelineSimulationResult Run(
        TimelineScenarioDocument document,
        IEnumerable<TimelineEffectBinding> bindings,
        SimulationEngine engine,
        DateTimeOffset startAt)
    {
        TimelineScenarioLoader.Validate(document);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(engine);
        if (engine.Clock.Now != startAt)
            throw new ArgumentException("Simulation clock must equal the scenario start time.", nameof(startAt));

        var eventsById = document.Events.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var bindingsById = new Dictionary<string, TimelineEffectBinding>(StringComparer.Ordinal);
        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(binding);
            if (string.IsNullOrWhiteSpace(binding.EventId) || !eventsById.ContainsKey(binding.EventId))
                throw new ArgumentException($"Binding references an unknown timeline event: '{binding.EventId}'.", nameof(bindings));
            if (!Enum.IsDefined(binding.Effect))
                throw new ArgumentOutOfRangeException(nameof(bindings), $"Unsupported effect: {binding.Effect}.");
            if (!bindingsById.TryAdd(binding.EventId, binding))
                throw new ArgumentException($"Multiple effect bindings target timeline event '{binding.EventId}'.", nameof(bindings));
            if ((binding.Effect == TimelineEffectKind.UseAction ||
                 binding.Effect == TimelineEffectKind.ApplyStatus) && binding.TargetId == 0)
                throw new ArgumentOutOfRangeException(nameof(bindings), "Action and status target ids must be non-zero.");
            if (binding.Effect == TimelineEffectKind.ApplyStatus && binding.Stacks < 1)
                throw new ArgumentOutOfRangeException(nameof(bindings), "Status stacks must be positive.");
        }

        var trace = new List<TimelineSimulationTrace>();
        var applied = 0;
        var rejected = 0;

        foreach (var occurrence in TimelineScenarioRunner.Run(document, startAt))
        {
            engine.AdvanceTo(occurrence.At);
            var before = Capture(engine);
            var outcome = occurrence.IsStart ? "started" : "ended";

            if (occurrence.IsStart && bindingsById.TryGetValue(occurrence.EventId, out var binding))
            {
                var timelineEvent = eventsById[occurrence.EventId];
                switch (binding.Effect)
                {
                    case TimelineEffectKind.UseAction:
                        outcome = engine.TryUseAction(binding.TargetId) ? "action-used" : "action-rejected";
                        break;
                    case TimelineEffectKind.ApplyStatus:
                        engine.ApplyStatus(
                            binding.TargetId,
                            binding.Stacks,
                            startAt.AddSeconds(timelineEvent.StartSeconds + timelineEvent.DurationSeconds));
                        outcome = "status-applied";
                        break;
                    case TimelineEffectKind.SetGlobalCooldown:
                        engine.SetGlobalCooldown(
                            startAt.AddSeconds(timelineEvent.StartSeconds + timelineEvent.DurationSeconds));
                        outcome = "global-cooldown-set";
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(bindings), $"Unsupported effect: {binding.Effect}.");
                }

                if (outcome == "action-rejected") rejected++;
                else applied++;
            }

            trace.Add(new TimelineSimulationTrace(occurrence, outcome, before, Capture(engine)));
        }

        var finishedAt = startAt.AddSeconds(document.DurationSeconds);
        engine.AdvanceTo(finishedAt);
        return new TimelineSimulationResult(
            document.Title,
            startAt,
            finishedAt,
            applied,
            rejected,
            Capture(engine),
            trace);
    }

    private static SimulationStateView Capture(SimulationEngine engine)
    {
        var actions = new SortedDictionary<uint, int>();
        foreach (var pair in engine.State.Actions)
            actions[pair.Key] = pair.Value.CurrentCharges;

        var statuses = new SortedDictionary<uint, int>();
        foreach (var pair in engine.State.Statuses)
            statuses[pair.Key] = pair.Value.Stacks;

        return new SimulationStateView(
            engine.Clock.Now,
            actions,
            statuses,
            engine.State.GlobalCooldownReadyAt,
            engine.State.IsGlobalCooldownReady(engine.Clock.Now));
    }
}
