namespace PromeRotation.Rebuilt.Engine;

public static class XaiverSkillSwitches
{
    public static bool Allows(IReadOnlyDictionary<uint, HashSet<uint>>? disabled, uint job, uint action, uint adjusted = 0)
    {
        if (job == 0 || action == 0) return false;
        if (disabled is null || !disabled.TryGetValue(job, out var rows) || rows is null) return true;
        return !rows.Contains(action) && (adjusted == 0 || !rows.Contains(adjusted));
    }

    public static bool Set(Dictionary<uint, HashSet<uint>> disabled, uint job, uint action, bool enabled)
    {
        if (job == 0 || action == 0) return false;
        if (!enabled)
        {
            if (!disabled.TryGetValue(job, out var existing) || existing is null)
                disabled[job] = existing = new HashSet<uint>();
            return existing.Add(action);
        }
        if (!disabled.TryGetValue(job, out var rows) || rows is null || !rows.Remove(action)) return false;
        if (rows.Count == 0) disabled.Remove(job);
        return true;
    }
}
