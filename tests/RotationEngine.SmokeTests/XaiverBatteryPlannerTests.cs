using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverBatteryPlannerTests
{
    internal static void Run()
    {
        var odd = XaiverBurstWindow.Forecast(62, 0);
        var active = XaiverBurstWindow.Forecast(118, 8);
        var safe = XaiverBatteryPlanner.Forecast(new(62, 2.5f, 0, 0, 0, 0, true, 0, true, 0, 90, 20));
        var unsafeShort = XaiverBatteryPlanner.Forecast(new(28, 2.5f, 0, 26, 25, 0, true, 0, false, 0, 100, 20));
        var unknown = XaiverBatteryPlanner.Forecast(new(null, 2.5f, 0, null, null, null, false, 0, false, 0, 100, 20));
        if (!safe.CanRebuild || safe.FirstOverflow != 10 ||
            !XaiverBatteryPlanner.IsOddMinuteQueen(odd, 90, safe) ||
            XaiverBatteryPlanner.IsOddMinuteQueen(odd, 80, safe) ||
            XaiverBatteryPlanner.IsOddMinuteQueen(odd, 90, unsafeShort) ||
            XaiverBatteryPlanner.IsOddMinuteQueen(XaiverBurstWindow.Forecast(37, 0), 90, safe) ||
            unsafeShort.CanRebuild || unsafeShort.FirstOverflow != 20 ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(XaiverBurstWindow.Forecast(28, 0), 100, unsafeShort) ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(active, 100, unsafeShort) ||
            XaiverBatteryPlanner.QueenTakesNextLegalWeave(active, 90, unsafeShort) ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(XaiverBurstWindow.Forecast(null, 0), 100, unknown) ||
            !XaiverBatteryPlanner.ShouldFillBeforeQueen(XaiverBurstWindow.Forecast(10, 0), 90) ||
            XaiverBatteryPlanner.ShouldFillBeforeQueen(XaiverBurstWindow.Forecast(28, 0), 90) ||
            XaiverBatteryPlanner.ShouldFillBeforeQueen(XaiverBurstWindow.Forecast(10, 0), 100))
            throw new Exception("MCH 90/100 timing, overflow, or measured refill scenarios regressed.");
        // The live report: 90 now, a +20 GCD next, and the refill forecast can't reach 100.
        var ninetyPlusTwenty = unsafeShort with { FirstOverflow = 10 };
        var ninetyPlusTen = unsafeShort with { FirstOverflow = 0 };
        var far = XaiverBurstWindow.Forecast(28, 0);
        var near = XaiverBurstWindow.Forecast(9, 0);
        var missingClock = XaiverBurstWindow.Forecast(null, 0);
        if (!XaiverBatteryPlanner.QueenTakesNextLegalWeave(far, 90, ninetyPlusTwenty) ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(missingClock, 90, ninetyPlusTwenty) ||
            XaiverBatteryPlanner.QueenTakesNextLegalWeave(far, 90, ninetyPlusTen) ||
            XaiverBatteryPlanner.QueenTakesNextLegalWeave(near, 90, ninetyPlusTwenty) ||
            XaiverBatteryPlanner.QueenTakesNextLegalWeave(active, 90, ninetyPlusTwenty) ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(near, 100, unsafeShort))
            throw new Exception("Known overcap must take the next weave without discarding an imminent 100-Battery window.");

        if (!XaiverBatteryPlanner.RecastFinishesBeforeNextGcd(.6f, 1.1f) ||
            XaiverBatteryPlanner.RecastFinishesBeforeNextGcd(1.2f, 1.1f) ||
            XaiverBatteryPlanner.RecastFinishesBeforeNextGcd(float.NaN, 1.1f) ||
            XaiverBatteryPlanner.RecastFinishesBeforeNextGcd(.1f, 0))
            throw new Exception("Only predict a tool when its real recast ends by the next GCD.");

        var sustained = new XaiverBatteryInputs(120, 2.5f, 0, 0, 0, 0, true, 0, true, 0, 0, 0);
        var eight = XaiverBatteryPlanner.ForecastHorizon(sustained, 0);
        if (!eight.Known || eight.Windows != 8 || eight.FullWindows != 8 ||
            eight.FirstWindowAt != 120 || eight.LastWindowAt != 960)
            throw new Exception("MCH horizon must cover all eight even bursts through 16 minutes.");

        var drift = XaiverBatteryPlanner.ForecastHorizon(sustained with { NextBurstSeconds = 116 }, 12);
        if (!drift.Known || drift.FirstWindowAt != 128 || drift.Windows != 7 ||
            drift.LastWindowAt != 848 || drift.LastWindowAt > XaiverBatteryPlanner.MaxCombatHorizonSeconds)
            throw new Exception("Do not round the next observed cooldown to a nominal even minute.");

        var damageStops = XaiverBatteryPlanner.ForecastHorizon(sustained with {
            AirAnchorReady = null, ChainSawReady = null, CanBuildCombo = false }, 0);
        if (!damageStops.Known || damageStops.Windows != 8 || damageStops.FullWindows != 0 ||
            XaiverBatteryPlanner.ForecastHorizon(sustained, 960).Known ||
            XaiverBatteryPlanner.ForecastHorizon(sustained with { NextBurstSeconds = null }, 0).Known)
            throw new Exception("Do not promise a Queen through missing generators, or plan beyond 16 minutes.");
    }
}
