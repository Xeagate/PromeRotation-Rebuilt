using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverTankRotationTests
{
    public static void Run()
    {
        if (!XaiverTankBurstPreparation.MaySpendInfuriate(50, 1, 2, false, true, false, true) ||
            XaiverTankBurstPreparation.MaySpendInfuriate(51, 1, 2, false, true, false, true) ||
            XaiverTankBurstPreparation.MaySpendInfuriate(50, 2, 2, true, false, false, true) ||
            XaiverTankBurstPreparation.MaySpendInfuriate(20, 1, 2, false, false, false, true))
            throw new Exception("Infuriate burst charge or gauge guard regressed.");
        if (!XaiverTankBurstPreparation.ShouldCreateCartridgeSpace(2, 3, false, 3, 5) ||
            XaiverTankBurstPreparation.ShouldCreateCartridgeSpace(2, 3, false, 3, float.PositiveInfinity) ||
            XaiverTankBurstPreparation.ShouldCreateCartridgeSpace(2, 3, false, 3, 6) ||
            XaiverTankBurstPreparation.ShouldCreateCartridgeSpace(1, 3, false, 3, 5) ||
            XaiverTankBurstPreparation.ShouldCreateCartridgeSpace(2, 3, true, 3, 5))
            throw new Exception("Bloodfest preparation requires real cooldowns, space to create and no active No Mercy.");

        var state = new XaiverTankCombatState(XaiverTankJob.Paladin, true, true, true, true, true,
            true, 50, 100, 1000, 0, false, false, true, false);
        var ready = new HashSet<XaiverTankIntent>(Enum.GetValues<XaiverTankIntent>());
        AssertPlan(state, XaiverTankIntent.HolyCircle, XaiverTankIntent.Sheltron);
        AssertPlan(state with { Gauge = 49, Mp = 999 }, XaiverTankIntent.AreaCombo, XaiverTankIntent.None);
        AssertPlan(state with { HasTarget = false }, XaiverTankIntent.None, XaiverTankIntent.Sheltron);

        var warrior = state with { Job = XaiverTankJob.Warrior, BurstWindow = false, InfuriateAtCap = true };
        AssertPlan(warrior, XaiverTankIntent.BeastAreaSpender, XaiverTankIntent.Infuriate);
        AssertPlan(warrior with { Gauge = 51 }, XaiverTankIntent.BeastAreaSpender, XaiverTankIntent.None);
        AssertPlan(warrior with { Gauge = 0, FreeGaugeSpender = true }, XaiverTankIntent.BeastAreaSpender, XaiverTankIntent.None);

        var darkKnight = state with { Job = XaiverTankJob.DarkKnight, SelfMitigationNeeded = false, Mp = 5999, ReservedMp = 3000 };
        AssertPlan(darkKnight, XaiverTankIntent.Quietus, XaiverTankIntent.None);
        AssertPlan(darkKnight with { Gauge = 49, Mp = 6000 }, XaiverTankIntent.AreaCombo, XaiverTankIntent.Flood);
        AssertPlan(darkKnight with { Mp = 0, DarkArts = true }, XaiverTankIntent.Quietus, XaiverTankIntent.Flood);
        AssertPlan(darkKnight with { SelfMitigationNeeded = true }, XaiverTankIntent.Quietus, XaiverTankIntent.TheBlackestNight);

        var gunbreaker = state with { Job = XaiverTankJob.Gunbreaker, Gauge = 2, GaugeCapacity = 3 };
        AssertPlan(gunbreaker, XaiverTankIntent.DoubleDown, XaiverTankIntent.Continuation);
        AssertPlan(gunbreaker with { Gauge = 1 }, XaiverTankIntent.GnashingFang, XaiverTankIntent.Continuation);
        AssertPlan(gunbreaker with { Gauge = 0, GcdReady = false, CanWeave = false }, XaiverTankIntent.None, XaiverTankIntent.None);
        ready.Remove(XaiverTankIntent.Continuation);
        AssertPlan(gunbreaker with { Gauge = 3, BurstWindow = false }, XaiverTankIntent.FatedCircle, XaiverTankIntent.None);
        AssertPlan(gunbreaker with { InCombat = false }, XaiverTankIntent.None, XaiverTankIntent.None);

        void AssertPlan(XaiverTankCombatState snapshot, XaiverTankIntent gcd, XaiverTankIntent offGcd)
        {
            if (XaiverTankRotation.Evaluate(snapshot, ready) != new XaiverTankPlan(gcd, offGcd))
                throw new Exception($"Unexpected tank plan for {snapshot}.");
        }
    }
}
