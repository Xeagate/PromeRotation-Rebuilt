namespace PromeRotation.Rebuilt.Simulation;

public enum SimulationEventKind { ActionChargeRestored, StatusExpired, GlobalCooldownReady }

public sealed record SimulationEvent(
    DateTimeOffset At,
    long Sequence,
    SimulationEventKind Kind,
    uint SubjectId,
    long Generation = 0);

/// <summary>Stable priority queue: equal-time events retain insertion order.</summary>
public sealed class SimulationEventQueue
{
    private readonly PriorityQueue<SimulationEvent, (long Ticks, long Sequence)> _queue = new();
    private long _nextSequence;

    public int Count => _queue.Count;

    public SimulationEvent Enqueue(DateTimeOffset at, SimulationEventKind kind, uint subjectId, long generation = 0)
    {
        var item = new SimulationEvent(at, _nextSequence++, kind, subjectId, generation);
        _queue.Enqueue(item, (at.UtcTicks, item.Sequence));
        return item;
    }

    public bool TryPeek(out SimulationEvent? item) => _queue.TryPeek(out item, out _);

    public bool TryDequeue(out SimulationEvent? item) => _queue.TryDequeue(out item, out _);
}
