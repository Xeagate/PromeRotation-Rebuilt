namespace PromeRotation.Rebuilt.Engine;

/// <summary>Summarizes synthetic party and healer resource state without selecting actions.</summary>
public sealed record XaiverHealerObservation(int LivingMembers, int FallenMembers,
    int MembersBelowThreshold, double? MeanLivingHealth, bool ResourceCapped, bool MpBelowReserve);

public static class XaiverHealerDiagnostics
{
    public static XaiverHealerObservation Inspect(string job, IReadOnlyList<double> partyHealth,
        double healthThreshold, int resource, int capacity, int mp, int mpReserve)
    {
        if (job is not ("WHM" or "SCH" or "AST" or "SGE"))
            throw new ArgumentException("Expected a healer job.", nameof(job));
        ArgumentNullException.ThrowIfNull(partyHealth);
        ValidateHealth(healthThreshold);
        if (capacity <= 0 || resource < 0 || resource > capacity)
            throw new ArgumentOutOfRangeException(nameof(resource));
        if (mp < 0 || mpReserve < 0)
            throw new ArgumentOutOfRangeException(nameof(mp));
        var values = partyHealth.ToArray();
        foreach (var hp in values) ValidateHealth(hp);
        var living = values.Where(hp => hp > 0).ToArray();
        return new XaiverHealerObservation(living.Length, values.Length - living.Length,
            living.Count(hp => hp < healthThreshold),
            living.Length == 0 ? null : living.Average(),
            resource == capacity, mp < mpReserve);
    }

    private static void ValidateHealth(double hp)
    {
        if (!double.IsFinite(hp) || hp < 0 || hp > 100)
            throw new ArgumentOutOfRangeException(nameof(hp));
    }
}
