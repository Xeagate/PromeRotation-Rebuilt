namespace PromeRotation.Rebuilt.Engine;

public readonly record struct XaiverBatteryInputs(float? NextBurstSeconds, float GcdSeconds, float FirstGcdSeconds,
    float? AirAnchorReady, float? ChainSawReady, float? DrillReady, bool CanFollowWithExcavator,
    float ExcavatorProcSeconds, bool CanBuildCombo, int ComboStep, int Battery, int NextGain);

public readonly record struct XaiverBatteryPlan(bool HasForecast, int HoldBattery, int RebuildBattery, int FirstOverflow)
{
    public bool CanRebuild => HasForecast && RebuildBattery == 100;
}

/// <summary>Slot-based projection for one stable-target interval, refreshed from live recasts.
/// Does not assume that a projected cast landed, does not invent unknown tool recasts,
/// and stops five seconds before the recurring burst to leave room for Queen's startup.</summary>
public static class XaiverBatteryPlanner
{
    public static XaiverBatteryPlan Forecast(XaiverBatteryInputs a)
    {
        if (a.Battery is < 0 or > 100 || a.NextGain is not (0 or 10 or 20)) return default;
        var knownOverflow = Math.Max(0, a.Battery + a.NextGain - 100);
        if (a.NextBurstSeconds is not float burst || !float.IsFinite(burst) || burst is < 0 or > 120 ||
            !float.IsFinite(a.GcdSeconds) || a.GcdSeconds is < 1.9f or > 3.5f ||
            !float.IsFinite(a.FirstGcdSeconds) || a.FirstGcdSeconds is < 0 or > 15)
            return new(false, a.Battery, 0, knownOverflow);

        var horizon = burst - 5;
        var air = ReadyAt(a.AirAnchorReady);
        var saw = ReadyAt(a.ChainSawReady);
        var drill = ReadyAt(a.DrillReady);
        var hasExcavator = a.CanFollowWithExcavator && float.IsFinite(a.ExcavatorProcSeconds) && a.ExcavatorProcSeconds > 0;
        var excExpires = hasExcavator ? a.ExcavatorProcSeconds : -1;
        var combo = Math.Clamp(a.ComboStep, 0, 2);
        var gained = 0;
        // Optimizing the summon, not a simulated raid rotation. These are legal generator slots.
        for (float at = a.FirstGcdSeconds; at <= horizon; at += a.GcdSeconds)
        {
            if (excExpires >= at)
            {
                gained += 20;
                excExpires = -1;
            }
            else if (at >= air)
            {
                gained += 20;
                air = at + 40;
            }
            else if (at >= saw)
            {
                gained += 20;
                saw = at + 60;
                if (a.CanFollowWithExcavator) excExpires = at + 30;
            }
            else if (at >= drill)
                drill = at + 20;
            else if (a.CanBuildCombo && ++combo == 3)
            {
                gained += 10;
                combo = 0;
            }
            if (gained >= 100)
                break;
        }

        return new(true, Math.Min(100, a.Battery + gained), Math.Min(100, gained), knownOverflow);

        static float ReadyAt(float? when) => when is float time && float.IsFinite(time) && time is >= 0 and <= 120
            ? time : float.PositiveInfinity;
    }

    public static bool IsOddMinuteQueen(XaiverBurstForecast window, int observedBattery, XaiverBatteryPlan plan) =>
        observedBattery == 90 && window.Phase == XaiverBurstPhase.Building &&
        window.SecondsToWindow is >= 50 and <= 70 && plan.CanRebuild;

    public static bool ShouldFillBeforeQueen(XaiverBurstForecast window, int observedBattery) =>
        observedBattery is >= 50 and < 100 &&
        (window.Phase == XaiverBurstPhase.Ready ||
         (window.SecondsToWindow is > 0 and <= 12 && window.Phase is (XaiverBurstPhase.Preparing or XaiverBurstPhase.Building)));

    public static bool QueenTakesNextLegalWeave(XaiverBurstForecast window, int observedBattery,
        XaiverBatteryPlan plan) =>
        IsOddMinuteQueen(window, observedBattery, plan) ||
        observedBattery == 100 && (window.Phase is XaiverBurstPhase.Ready or XaiverBurstPhase.Active ||
            window.Phase == XaiverBurstPhase.Preparing && window.SecondsToWindow is > 0 and <= 6 ||
            plan.FirstOverflow > 0 && (plan.CanRebuild || !plan.HasForecast));
}
