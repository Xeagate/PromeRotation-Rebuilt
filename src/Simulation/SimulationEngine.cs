namespace XaiverRotation.Simulation;

/// <summary>Deterministic offline state simulator. It has no game-client or network integration.</summary>
public sealed class SimulationEngine
{
    private readonly SimulationEventQueue _events = new();
    private readonly Dictionary<uint, long> _statusGenerations = new();
    private readonly HashSet<uint> _rechargeScheduled = new();

    public SimulationEngine(VirtualClock clock, SimulationState state)
    {
        Clock = clock ?? throw new ArgumentNullException(nameof(clock));
        State = state ?? throw new ArgumentNullException(nameof(state));
    }

    public VirtualClock Clock { get; }
    public SimulationState State { get; }
    public int PendingEvents => _events.Count;

    public bool TryUseAction(uint actionId)
    {
        if (!State.Actions.TryGetValue(actionId, out var action) || !State.ConsumeCharge(actionId))
            return false;
        if (_rechargeScheduled.Add(actionId))
            _events.Enqueue(Clock.Now + action.RechargeDuration, SimulationEventKind.ActionChargeRestored, actionId);
        return true;
    }

    public void BeginActionRecharge(uint actionId, DateTimeOffset firstRecoveryAt)
    {
        if (!State.Actions.TryGetValue(actionId, out var action))
            throw new ArgumentException("Action must be registered before scheduling recovery.", nameof(actionId));
        if (firstRecoveryAt < Clock.Now)
            throw new ArgumentOutOfRangeException(nameof(firstRecoveryAt));
        if (action.CurrentCharges >= action.MaximumCharges) return;
        if (_rechargeScheduled.Add(actionId))
            _events.Enqueue(firstRecoveryAt, SimulationEventKind.ActionChargeRestored, actionId);
    }

    public void ApplyStatus(uint statusId, int stacks, DateTimeOffset expiresAt)
    {
        if (stacks < 1) throw new ArgumentOutOfRangeException(nameof(stacks));
        if (expiresAt <= Clock.Now) throw new ArgumentOutOfRangeException(nameof(expiresAt));
        var generation = _statusGenerations.GetValueOrDefault(statusId) + 1;
        _statusGenerations[statusId] = generation;
        State.SetStatus(new SimulatedStatusEffect(statusId, stacks, expiresAt, generation));
        _events.Enqueue(expiresAt, SimulationEventKind.StatusExpired, statusId, generation);
    }

    public void SetGlobalCooldown(DateTimeOffset readyAt)
    {
        if (readyAt < Clock.Now) throw new ArgumentOutOfRangeException(nameof(readyAt));
        State.SetGlobalCooldownReadyAt(readyAt);
        _events.Enqueue(readyAt, SimulationEventKind.GlobalCooldownReady, 0);
    }

    public void AdvanceTo(DateTimeOffset target)
    {
        if (target < Clock.Now) throw new InvalidOperationException("Simulation time cannot move backwards.");
        while (_events.TryPeek(out var next) && next is not null && next.At <= target)
        {
            _events.TryDequeue(out next);
            if (next is null) continue;
            Clock.Seek(next.At);
            switch (next.Kind)
            {
                case SimulationEventKind.ActionChargeRestored:
                    _rechargeScheduled.Remove(next.SubjectId);
                    if (State.RestoreCharge(next.SubjectId) &&
                        State.Actions.TryGetValue(next.SubjectId, out var action) &&
                        _rechargeScheduled.Add(next.SubjectId))
                        _events.Enqueue(Clock.Now + action.RechargeDuration,
                            SimulationEventKind.ActionChargeRestored, next.SubjectId);
                    break;
                case SimulationEventKind.StatusExpired:
                    State.ExpireStatus(next.SubjectId, next.Generation);
                    break;
                case SimulationEventKind.GlobalCooldownReady:
                    break;
                default:
                    throw new InvalidOperationException($"Unknown simulation event: {next.Kind}");
            }
        }
        Clock.Seek(target);
    }
}
