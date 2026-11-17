namespace PromeRotation.Rebuilt.Simulation;

/// <summary>Monotonic virtual clock for repeatable offline simulation.</summary>
public sealed class VirtualClock(DateTimeOffset? start = null)
{
    public DateTimeOffset Now { get; private set; } = start ?? DateTimeOffset.UnixEpoch;

    public void Advance(TimeSpan amount)
    {
        if (amount < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(amount));
        Now += amount;
    }

    public void Seek(DateTimeOffset instant)
    {
        if (instant < Now)
            throw new InvalidOperationException("Create a fresh simulation to replay earlier time.");
        Now = instant;
    }
}
