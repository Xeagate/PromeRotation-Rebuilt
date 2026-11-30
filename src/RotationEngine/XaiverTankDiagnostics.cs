namespace PromeRotation.Rebuilt.Engine;

/// <summary>Observes caller-supplied synthetic tank state; never selects or submits actions.</summary>
public static class XaiverTankDiagnostics
{
    public static IReadOnlyList<string> Inspect(string job, int resource, int capacity,
        double healthPercent, int activeMitigations, int? mp = null, int? reservedMp = null)
    {
        if (job is not ("PLD" or "WAR" or "DRK" or "GNB"))
            throw new ArgumentException("Expected a tank job.", nameof(job));
        if (capacity <= 0 || resource < 0 || resource > capacity)
            throw new ArgumentOutOfRangeException(nameof(resource));
        if (!double.IsFinite(healthPercent) || healthPercent < 0 || healthPercent > 100)
            throw new ArgumentOutOfRangeException(nameof(healthPercent));
        if (activeMitigations < 0)
            throw new ArgumentOutOfRangeException(nameof(activeMitigations));
        if (mp.HasValue != reservedMp.HasValue || mp is < 0 || reservedMp is < 0)
            throw new ArgumentException("MP and reserve must be supplied together and nonnegative.");
        var notes = new List<string>();
        if (resource == capacity) notes.Add("Resource is capped.");
        if (healthPercent == 0) notes.Add("Health is zero.");
        if (activeMitigations > 1) notes.Add("Multiple mitigation effects reported; review overlap.");
        if (mp.HasValue && reservedMp.HasValue && mp.Value < reservedMp.Value)
            notes.Add("MP is below the configured reserve.");
        return notes.AsReadOnly();
    }
}
