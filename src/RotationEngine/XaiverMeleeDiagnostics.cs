namespace PromeRotation.Rebuilt.Engine;

public sealed record XaiverMeleeObservation(bool ResourceCapped, bool ComboExpired,
    bool BuffExpired, bool TargetOutsideConfiguredRange);

/// <summary>Observes synthetic melee state using caller-supplied limits.</summary>
public static class XaiverMeleeDiagnostics
{
    public static XaiverMeleeObservation Inspect(string job, double resource, double capacity,
        double comboRemaining, double buffRemaining, double targetDistance, double configuredRange)
    {
        if (job is not ("MNK" or "DRG" or "NIN" or "SAM" or "RPR" or "VPR"))
            throw new ArgumentException("Expected a melee job.", nameof(job));
        foreach (var value in new[] { resource, capacity, comboRemaining, buffRemaining, targetDistance, configuredRange })
            if (!double.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
        if (capacity <= 0 || resource > capacity || configuredRange <= 0)
            throw new ArgumentException("Invalid resource or range limits.");
        return new(resource == capacity, comboRemaining == 0, buffRemaining == 0,
            targetDistance > configuredRange);
    }
}
