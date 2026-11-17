namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Deterministic synthetic fixtures for unit/smoke tests. All IDs are invented
/// test tokens and must never be treated as real game action or status IDs.
/// </summary>
public static class XaiverSyntheticSnapshots
{
    public const uint TestBasicAction = 700001;
    public const uint TestBurstAction = 700002;
    public const uint TestDamageBuff = 790001;
    public const uint TestTargetDebuff = 790002;

    public static CombatSnapshot Create(
        string job = "PLD",
        bool inCombat = true,
        double gcdRemainingSeconds = 0,
        bool basicActionReady = true,
        bool burstActionReady = true,
        IEnumerable<uint>? playerStatuses = null,
        IEnumerable<uint>? targetStatuses = null)
    {
        return new CombatSnapshot(
            DateTimeOffset.UnixEpoch.AddSeconds(1),
            job,
            inCombat,
            gcdRemainingSeconds,
            new Dictionary<uint, ActionSnapshot>
            {
                [TestBasicAction] = new(TestBasicAction, true, basicActionReady, 0, 1, 1, true),
                [TestBurstAction] = new(TestBurstAction, true, burstActionReady, 0, 1, 1, false)
            },
            new HashSet<uint>(playerStatuses ?? Array.Empty<uint>()),
            new HashSet<uint>(targetStatuses ?? Array.Empty<uint>()));
    }
}
