namespace PromeRotation.Rebuilt.Engine;

public sealed record XaiverCasterObservation(bool ResourceCapped, bool MpBelowReserve,
    bool MovingDuringCast, bool TimerExpired);

/// <summary>Observes synthetic caster state using explicit caller-supplied limits.</summary>
public static class XaiverCasterDiagnostics
{
    public static XaiverCasterObservation Inspect(string job, double resource, double capacity,
        int mp, int mpReserve, bool moving, double castRemaining, double timerRemaining)
    {
        if (job is not ("BLM" or "SMN" or "RDM" or "PCT"))
            throw new ArgumentException("Expected a magical ranged job.", nameof(job));
        foreach (var value in new[] { resource, capacity, castRemaining, timerRemaining })
            if (!double.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
        if (capacity <= 0 || resource > capacity || mp < 0 || mpReserve < 0)
            throw new ArgumentException("Invalid resource limits.");
        return new(resource == capacity, mp < mpReserve, moving && castRemaining > 0,
            timerRemaining == 0);
    }
}
