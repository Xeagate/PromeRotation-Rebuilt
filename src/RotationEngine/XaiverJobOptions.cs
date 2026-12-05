namespace XaiverRotation.Engine;

public static class XaiverJobOptions
{
    public static bool ValidPriority(XaiverTargetPriority priority) => priority is
        XaiverTargetPriority.HighestHp or XaiverTargetPriority.LowestHp or
        XaiverTargetPriority.HighestHpPercent or XaiverTargetPriority.LowestHpPercent;

    public static XaiverTargetPriority TargetPriority(uint job, XaiverTargetPriority global,
        IReadOnlyDictionary<uint, XaiverTargetPriority>? overrides)
    {
        if (job != 0 && overrides is not null && overrides.TryGetValue(job, out var value) && ValidPriority(value))
            return value;
        return ValidPriority(global) ? global : XaiverTargetPriority.HighestHp;
    }

    public static bool TrueNorth(uint job, bool global, IReadOnlyDictionary<uint, bool>? overrides) =>
        job != 0 && XaiverRoleLab.Find(job).Role == "Melee" && overrides is not null &&
        overrides.TryGetValue(job, out var value) ? value : global;

    public static bool ClearDisabledSkills(Dictionary<uint, HashSet<uint>>? disabled, uint job) =>
        job != 0 && XaiverRoleLab.Find(job).Row == job && disabled?.Remove(job) == true;
}
