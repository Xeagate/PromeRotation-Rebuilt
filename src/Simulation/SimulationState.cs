namespace XaiverRotation.Simulation;

public sealed class SimulatedActionState
{
    public SimulatedActionState(uint actionId, int maximumCharges, int currentCharges, TimeSpan rechargeDuration)
    {
        if (maximumCharges < 1) throw new ArgumentOutOfRangeException(nameof(maximumCharges));
        if (currentCharges < 0 || currentCharges > maximumCharges) throw new ArgumentOutOfRangeException(nameof(currentCharges));
        if (rechargeDuration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(rechargeDuration));
        ActionId = actionId;
        MaximumCharges = maximumCharges;
        CurrentCharges = currentCharges;
        RechargeDuration = rechargeDuration;
    }

    public uint ActionId { get; }
    public int MaximumCharges { get; }
    public int CurrentCharges { get; internal set; }
    public TimeSpan RechargeDuration { get; }
}

public sealed record SimulatedStatusEffect(uint StatusId, int Stacks, DateTimeOffset ExpiresAt, long Generation);

public sealed class SimulationState
{
    private readonly Dictionary<uint, SimulatedActionState> _actions = new();
    private readonly Dictionary<uint, SimulatedStatusEffect> _statuses = new();

    public IReadOnlyDictionary<uint, SimulatedActionState> Actions => _actions;
    public IReadOnlyDictionary<uint, SimulatedStatusEffect> Statuses => _statuses;
    public DateTimeOffset? GlobalCooldownReadyAt { get; private set; }
    public bool IsGlobalCooldownReady(DateTimeOffset at) => GlobalCooldownReadyAt is null || at >= GlobalCooldownReadyAt.Value;

    public void RegisterAction(SimulatedActionState action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!_actions.TryAdd(action.ActionId, action))
            throw new ArgumentException("An action with this ID is already registered.", nameof(action));
    }

    public void SetGlobalCooldownReadyAt(DateTimeOffset readyAt) => GlobalCooldownReadyAt = readyAt;

    internal bool ConsumeCharge(uint actionId)
    {
        if (!_actions.TryGetValue(actionId, out var action) || action.CurrentCharges <= 0)
            return false;
        action.CurrentCharges--;
        return true;
    }

    internal bool RestoreCharge(uint actionId)
    {
        if (!_actions.TryGetValue(actionId, out var action) || action.CurrentCharges >= action.MaximumCharges)
            return false;
        action.CurrentCharges++;
        return action.CurrentCharges < action.MaximumCharges;
    }

    internal void SetStatus(SimulatedStatusEffect effect) => _statuses[effect.StatusId] = effect;

    internal void ExpireStatus(uint statusId, long generation)
    {
        if (_statuses.TryGetValue(statusId, out var current) && current.Generation == generation)
            _statuses.Remove(statusId);
    }
}
