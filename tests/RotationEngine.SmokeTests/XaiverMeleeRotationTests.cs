using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverMeleeRotationTests
{
    public static void Run()
    {
        var ready = new HashSet<XaiverMeleeIntent>(Enum.GetValues<XaiverMeleeIntent>());
        var monk = new XaiverMeleeState(XaiverMeleeJob.Monk, true, true, true, true, true, true, 5, ready);
        Check(monk, XaiverMeleeIntent.MasterfulBlitz, XaiverMeleeIntent.AreaChakra);
        Check(monk with { PrimaryResource = 4 }, XaiverMeleeIntent.MasterfulBlitz, XaiverMeleeIntent.Brotherhood);
        Check(monk with { PrimaryResource = 10, AreaMode = false }, XaiverMeleeIntent.MasterfulBlitz, XaiverMeleeIntent.SingleChakra);

        var dragoon = monk with { Job = XaiverMeleeJob.Dragoon, PrimaryResource = 0 };
        Check(dragoon, XaiverMeleeIntent.AreaCombo, XaiverMeleeIntent.BattleLitany);
        Check(dragoon with { LifeOfTheDragon = true }, XaiverMeleeIntent.AreaCombo, XaiverMeleeIntent.Stardiver);
        if (!XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, true, null, 0, false, false, false) ||
            !XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, false, "Fang and Claw", 2500, true, true, false) ||
            !XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, false, "Wheeling Thrust", 4000, true, false, true) ||
            XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, false, "Wheeling Thrust", 2500, true, true, false) ||
            XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, false, "Fang and Claw", 4001, true, true, false) ||
            XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, false, "Fang and Claw", 2500, false, true, false) ||
            XaiverDragoonPolicy.MayCheckDirectDrakesbane(false, true, "Fang and Claw", 1000, true, true, false) ||
            XaiverDragoonPolicy.MayCheckDirectDrakesbane(true, false, "Drakesbane", 1000, true, true, false))
            throw new Exception("DRG direct Drakesbane needs native combo or a fresh, compatible accepted positional.");


        var ninja = monk with { Job = XaiverMeleeJob.Ninja, PrimaryResource = 50 };
        Check(ninja, XaiverMeleeIntent.Ninjutsu, XaiverMeleeIntent.Bunshin);
        Check(ninja with { PrimaryResource = 49 }, XaiverMeleeIntent.Ninjutsu, XaiverMeleeIntent.None);
        Check(ninja with { PrimaryResource = 90, BurstWindow = false }, XaiverMeleeIntent.Ninjutsu, XaiverMeleeIntent.AreaNinki);

        var samurai = monk with { Job = XaiverMeleeJob.Samurai, PrimaryResource = 25 };
        Check(samurai, XaiverMeleeIntent.TsubameGaeshi, XaiverMeleeIntent.Kyuten);
        Check(samurai with { PrimaryResource = 24 }, XaiverMeleeIntent.TsubameGaeshi, XaiverMeleeIntent.None);

        var reaper = monk with { Job = XaiverMeleeJob.Reaper, PrimaryResource = 50, SecondaryResource = 49 };
        Check(reaper, XaiverMeleeIntent.ShroudFollowUp, XaiverMeleeIntent.GrimSwathe);
        Check(reaper with { SecondaryResource = 50 }, XaiverMeleeIntent.ShroudFollowUp, XaiverMeleeIntent.Enshroud);

        ready.Remove(XaiverMeleeIntent.ReawakenFollowUp);
        var viper = monk with { Job = XaiverMeleeJob.Viper, PrimaryResource = 49 };
        Check(viper, XaiverMeleeIntent.AreaCombo, XaiverMeleeIntent.SerpentsIre);
        Check(viper with { PrimaryResource = 50 }, XaiverMeleeIntent.Reawaken, XaiverMeleeIntent.SerpentsIre);
        Check(viper with { PrimaryResource = 0, FreeReawaken = true }, XaiverMeleeIntent.Reawaken, XaiverMeleeIntent.None);
        Check(viper with { HasTarget = false }, XaiverMeleeIntent.None, XaiverMeleeIntent.None);
        Check(viper with { GcdReady = false, CanWeave = false }, XaiverMeleeIntent.None, XaiverMeleeIntent.None);
    }

    private static void Check(XaiverMeleeState state, XaiverMeleeIntent gcd, XaiverMeleeIntent offGcd)
    {
        var plan = XaiverMeleeRotation.Evaluate(state);
        if (plan != new XaiverMeleePlan(gcd, offGcd))
            throw new Exception($"Expected {gcd}/{offGcd} for {state.Job}, observed {plan}.");
    }
}
