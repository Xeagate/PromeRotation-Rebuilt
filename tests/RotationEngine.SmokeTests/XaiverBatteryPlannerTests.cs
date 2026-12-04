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
            XaiverBatteryPlanner.QueenTakesNextLegalWeave(XaiverBurstWindow.Forecast(28, 0), 100, unsafeShort) ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(active, 100, unsafeShort) ||
            XaiverBatteryPlanner.QueenTakesNextLegalWeave(active, 90, unsafeShort) ||
            !XaiverBatteryPlanner.QueenTakesNextLegalWeave(XaiverBurstWindow.Forecast(null, 0), 100, unknown) ||
            !XaiverBatteryPlanner.ShouldFillBeforeQueen(XaiverBurstWindow.Forecast(10, 0), 90) ||
            XaiverBatteryPlanner.ShouldFillBeforeQueen(XaiverBurstWindow.Forecast(28, 0), 90) ||
            XaiverBatteryPlanner.ShouldFillBeforeQueen(XaiverBurstWindow.Forecast(10, 0), 100))
            throw new Exception("MCH 90/100 timing, overflow, or measured refill scenarios regressed.");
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
