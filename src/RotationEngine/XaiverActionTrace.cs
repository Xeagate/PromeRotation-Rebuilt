namespace PromeRotation.Rebuilt.Engine;

public readonly record struct XaiverActionTraceEntry(uint Row, string Name, long Tick);

public sealed class XaiverActionTrace
{
    private readonly Queue<XaiverActionTraceEntry> entries = new();
    private readonly int capacity;

    public XaiverActionTrace(int capacity = 6)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        this.capacity = capacity;
    }

    public void Clear() => entries.Clear();

    public void Accepted(uint row, string name, long now)
    {
        if (row == 0 || string.IsNullOrWhiteSpace(name)) return;
        if (entries.Count == capacity) entries.Dequeue();
        entries.Enqueue(new(row, name, now));
    }

    public IReadOnlyList<XaiverActionTraceEntry> NewestFirst() => entries.Reverse().ToArray();
}
