namespace PromeRotation.Rebuilt.Simulation;

public enum TimelineEffectKind
{
    UseAction,
    ApplyStatus,
    SetGlobalCooldown
}

/// <summary>
/// Explicitly maps a timeline event to a synthetic simulation effect.
/// Multiple bindings may target one event; their input order is the execution order.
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
/// Runs explicitly bound effects against a deterministic offline simulator.
/// Effects execute in binding declaration order at the event's start boundary.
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
        var bindingsById = new Dictionary<string, List<TimelineEffectBinding>>(StringComparer.Ordinal);
        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(binding);
            if (string.IsNullOrWhiteSpace(binding.EventId) || !eventsById.ContainsKey(binding.EventId))
                throw new ArgumentException($"Binding references an unknown timeline event: '{binding.EventId}'.", nameof(bindings));
            if (!Enum.IsDefined(binding.Effect))
                throw new ArgumentOutOfRangeException(nameof(bindings), $"Unsupported effect: {binding.Effect}.");
            if ((binding.Effect == TimelineEffectKind.UseAction ||
                 binding.Effect == TimelineEffectKind.ApplyStatus) && binding.TargetId == 0)
                throw new ArgumentOutOfRangeException(nameof(bindings), "Action and status target ids must be non-zero.");
            if (binding.Effect == TimelineEffectKind.ApplyStatus && binding.Stacks < 1)
                throw new ArgumentOutOfRangeException(nameof(bindings), "Status stacks must be positive.");

            if (!bindingsById.TryGetValue(binding.EventId, out var eventBindings))
            {
                eventBindings = new List<TimelineEffectBinding>();
                bindingsById.Add(binding.EventId, eventBindings);
            }
            eventBindings.Add(binding);
        }

        var trace = new List<TimelineSimulationTrace>();
        var applied = 0;
        var rejected = 0;

        foreach (var occurrence in TimelineScenarioRunner.Run(document, startAt))
        {
            engine.AdvanceTo(occurrence.At);
            var before = Capture(engine);
            var outcomes = new List<string> { occurrence.IsStart ? "started" : "ended" };

            if (occurrence.IsStart && bindingsById.TryGetValue(occurrence.EventId, out var eventBindings))
            {
                outcomes.Clear();
                var timelineEvent = eventsById[occurrence.EventId];
                foreach (var binding in eventBindings)
                {
                    var outcome = Apply(binding, timelineEvent, startAt, engine);
                    outcomes.Add(outcome);
                    if (outcome == "action-rejected") rejected++;
                    else applied++;
                }
            }

            trace.Add(new TimelineSimulationTrace(
                occurrence,
                string.Join(";", outcomes),
                before,
                Capture(engine)));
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

    private static string Apply(
        TimelineEffectBinding binding,
        TimelineScenarioEvent timelineEvent,
        DateTimeOffset startAt,
        SimulationEngine engine)
    {
        switch (binding.Effect)
        {
            case TimelineEffectKind.UseAction:
                return engine.TryUseAction(binding.TargetId) ? "action-used" : "action-rejected";
            case TimelineEffectKind.ApplyStatus:
                engine.ApplyStatus(
                    binding.TargetId,
                    binding.Stacks,
                    startAt.AddSeconds(timelineEvent.StartSeconds + timelineEvent.DurationSeconds));
                return "status-applied";
            case TimelineEffectKind.SetGlobalCooldown:
                engine.SetGlobalCooldown(
                    startAt.AddSeconds(timelineEvent.StartSeconds + timelineEvent.DurationSeconds));
                return "global-cooldown-set";
            default:
                throw new ArgumentOutOfRangeException(nameof(binding), $"Unsupported effect: {binding.Effect}.");
        }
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
