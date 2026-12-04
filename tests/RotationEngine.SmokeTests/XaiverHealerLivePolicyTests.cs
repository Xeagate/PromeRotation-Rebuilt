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
        if (result.Target != 2 || !result.Group || result.TargetHpPercent != 20)
            throw new Exception("Healer priority must respect target and group range separately.");
        var single = XaiverHealerLivePolicy.Observe([new(1, 20, 100, 1), new(1, 20, 100, 1), new(2, 70, 100, 1)]);
        if (single.Target != 1 || single.Group)
            throw new Exception("Duplicate targets and threshold boundaries must not inflate group healing.");
        if (!XaiverHealerLivePolicy.UseBenediction(result.TargetHpPercent) ||
            XaiverHealerLivePolicy.UseBenediction(25.1) || XaiverHealerLivePolicy.UseBenediction(0) ||
            XaiverHealerLivePolicy.UseBenediction(double.NaN))
            throw new Exception("Emergency Benediction can target only a live critical triage recipient.");
        if (!XaiverHealerLivePolicy.InSelfAreaDamageRange(8, 8) ||
            XaiverHealerLivePolicy.InSelfAreaDamageRange(6, 5) ||
            XaiverHealerLivePolicy.InSelfAreaDamageRange(float.NaN, 8))
            throw new Exception("Each self-centered damage spell must respect its actual radius.");
        if (!XaiverHealerLivePolicy.CanSpendLordOfCrowns(20, true, true, false) ||
            !XaiverHealerLivePolicy.CanSpendLordOfCrowns(1, false, false, false) ||
            !XaiverHealerLivePolicy.CanSpendLordOfCrowns(2, false, true, true) ||
            XaiverHealerLivePolicy.CanSpendLordOfCrowns(1, false, true, false) ||
            XaiverHealerLivePolicy.CanSpendLordOfCrowns(20.1f, true, false, true))
            throw new Exception("The Lord should consume only a held offensive crown against an enemy in self-AoE range.");
        if (XaiverHealerLivePolicy.Observe([new(1,0,100,0),new(2,71,100,0),new(3,150,100,0)]).Target != 0)
            throw new Exception("Dead, invalid and healthy observations must not trigger healing.");
    }
}
