namespace PromeRotation.Rebuilt.Engine;

public enum XaiverTargetPriority
{
    Manual,
    HighestHp,
    LowestHp,
    HighestHpPercent,
    LowestHpPercent,
}

public readonly record struct XaiverTargetSample(ulong Id, uint CurrentHp, uint MaxHp)
{
    public bool IsValid => Id != 0 && CurrentHp != 0 && CurrentHp <= MaxHp;
}

public static class XaiverTargetRanking
{
    public static bool AllowsAutoCandidate(bool inCombat, bool targetingLocalOrParty,
        float distanceToHitbox)
        => inCombat && targetingLocalOrParty &&
           float.IsFinite(distanceToHitbox) && distanceToHitbox is >= 0 and <= 25;

    public static bool Prefers(XaiverTargetPriority priority, XaiverTargetSample candidate,
        XaiverTargetSample incumbent, ulong previousTarget)
    {
        if (!candidate.IsValid || priority == XaiverTargetPriority.Manual || !Enum.IsDefined(priority))
            return false;
        if (!incumbent.IsValid)
            return true;
        var comparison = priority is XaiverTargetPriority.HighestHpPercent or XaiverTargetPriority.LowestHpPercent
            ? ((ulong)candidate.CurrentHp * incumbent.MaxHp).CompareTo((ulong)incumbent.CurrentHp * candidate.MaxHp)
            : candidate.CurrentHp.CompareTo(incumbent.CurrentHp);
        if (comparison != 0)
            return priority is XaiverTargetPriority.HighestHp or XaiverTargetPriority.HighestHpPercent
                ? comparison > 0 : comparison < 0;
        if ((candidate.Id == previousTarget) != (incumbent.Id == previousTarget))
            return candidate.Id == previousTarget;
        return candidate.Id < incumbent.Id;
    }
}
