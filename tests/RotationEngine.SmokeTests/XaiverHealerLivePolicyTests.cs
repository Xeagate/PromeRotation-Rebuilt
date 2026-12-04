using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverHealerLivePolicyTests
{
    internal static void Run()
    {
        var result = XaiverHealerLivePolicy.Observe(
        [
            new(1, 49, 100, 10), new(2, 20, 100, 28), new(3, 55, 100, 15),
            new(4, 1, 100, 29), new(5, 0, 100, 1), new(6, 5, 10, float.NaN),
        ]);
        if (result.Target != 2 || !result.Group)
            throw new Exception("Healer priority must respect target and group range separately.");
        var single = XaiverHealerLivePolicy.Observe([new(1, 20, 100, 1), new(1, 20, 100, 1), new(2, 70, 100, 1)]);
        if (single.Target != 1 || single.Group)
            throw new Exception("Duplicate targets and threshold boundaries must not inflate group healing.");
        if (XaiverHealerLivePolicy.Observe([new(1,0,100,0),new(2,71,100,0),new(3,150,100,0)]).Target != 0)
            throw new Exception("Dead, invalid and healthy observations must not trigger healing.");
    }
}
