namespace PromeRotation.Rebuilt.Engine;

public readonly record struct XaiverHealerAlly(ulong Id, uint Hp, uint MaxHp, float Distance);
public readonly record struct XaiverHealingNeed(ulong Target, bool Group, double TargetHpPercent = 100);

public static class XaiverHealerLivePolicy
{
    public static bool MayRecoverMpWhenTriageBlocked(bool nativeWeaveOpen, bool hasHostileAnchor,
        bool healReady, uint currentMp) =>
        nativeWeaveOpen && hasHostileAnchor && !healReady && currentMp < 7500;

    public static bool MayRecoverFairy(long absentMilliseconds, long sinceAcceptedSummonMilliseconds) =>
        absentMilliseconds >= 1_000 && sinceAcceptedSummonMilliseconds >= 6_000;

    public static bool UseBenediction(double hpPercent) => double.IsFinite(hpPercent) && hpPercent is > 0 and <= 25;

    public static bool InSelfAreaDamageRange(float enemyEdgeDistance, float radius) =>
        float.IsFinite(enemyEdgeDistance) && float.IsFinite(radius) && radius > 0 && enemyEdgeDistance <= radius;

    public static bool CanSpendLordOfCrowns(float enemyEdgeDistance, bool divinationActive,
        bool divinationEnabled, bool nextDrawReady) =>
        InSelfAreaDamageRange(enemyEdgeDistance, 20) &&
        (divinationActive || !divinationEnabled || nextDrawReady);

    public static XaiverHealingNeed Observe(IEnumerable<XaiverHealerAlly> allies)
    {
        var seen = new HashSet<ulong>();
        var priority = 100.0;
        ulong target = 0;
        var groupCount = 0;
        foreach (var ally in allies)
        {
            if (ally.Id == 0 || ally.Hp == 0 || ally.MaxHp == 0 || ally.Hp > ally.MaxHp ||
                !float.IsFinite(ally.Distance) || ally.Distance is < 0 or > 28 ||
                !seen.Add(ally.Id))
                continue;
            var hp = 100.0 * ally.Hp / ally.MaxHp;
            if (hp < 70 && ally.Distance <= 15) groupCount++;
            if (hp < 70 && (hp < priority || (hp == priority && ally.Id < target)))
            {
                priority = hp;
                target = ally.Id;
            }
        }
        return new(target, groupCount >= 2, priority);
    }
}
