namespace PromeRotation.Rebuilt.Engine;

public readonly record struct XaiverBatteryInputs(float? NextBurstSeconds, float GcdSeconds, float FirstGcdSeconds,
    float? AirAnchorReady, float? ChainSawReady, float? DrillReady, bool CanFollowWithExcavator,
    float ExcavatorProcSeconds, bool CanBuildCombo, int ComboStep, int Battery, int NextGain);

public readonly record struct XaiverBatteryPlan(bool HasForecast, int HoldBattery, int RebuildBattery, int FirstOverflow)
{
    public bool CanRebuild => HasForecast && RebuildBattery == 100;
}

public readonly record struct XaiverBatteryHorizon(bool Known, int Windows, int FullWindows,
    int OddMinuteSummons, float FirstWindowAt, float LastWindowAt);

/// <summary>Slot-based projection for one stable-target interval, refreshed from live recasts.
/// Does not assume that a projected cast landed, does not invent unknown tool recasts,
/// and stops five seconds before the recurring burst to leave room for Queen's startup.</summary>
public static class XaiverBatteryPlanner
{
    public const float MaxCombatHorizonSeconds = 16 * 60;
    private const float BurstInterval = 120;
    private const float QueenLead = 5;

    public static XaiverBatteryPlan Forecast(XaiverBatteryInputs a)
    {
        if (a.Battery is < 0 or > 100 || a.NextGain is not (0 or 10 or 20)) return default;
        var knownOverflow = Math.Max(0, a.Battery + a.NextGain - 100);
        if (!TryReadClock(a, out var burst))
            return new(false, a.Battery, 0, knownOverflow);

        var tools = new ToolTimeline(a);
        var gained = CountUntil(tools, a.FirstGcdSeconds, burst - QueenLead, a.GcdSeconds);
        return new(true, Math.Min(100, a.Battery + gained), gained, knownOverflow);
    }

    /// <summary>Forecast the observed next anchor and its subsequent windows, capped at 16 minutes
    /// from the current combat session's start. Future anchors are estimates and get recomputed.</summary>
    public static XaiverBatteryHorizon ForecastHorizon(XaiverBatteryInputs a, float combatElapsed)
    {
        if (a.Battery is < 0 or > 100 || !TryReadClock(a, out var first) ||
            !float.IsFinite(combatElapsed) || combatElapsed is < 0 or >= MaxCombatHorizonSeconds)
            return default;

        var limit = MaxCombatHorizonSeconds - combatElapsed;
        var firstAbsolute = combatElapsed + first;
        if (first > limit) return new(true, 0, 0, 0, firstAbsolute, firstAbsolute);
        var finalSlot = Math.Min(limit, first + (int)MathF.Floor((limit - first) / BurstInterval) * BurstInterval);
        var tools = new ToolTimeline(a);
        var battery = a.Battery;
        var nextWindow = first;
        var oddUsed = false;
        var windows = 0;
        var full = 0;
        var odd = 0;
        var lastAbsolute = firstAbsolute;

        // Has forecast at t=0 even if the first live GCD is still locked; Queen is an oGCD.
        for (float at = 0; at <= finalSlot + .01f;)
        {
            if (!oddUsed && nextWindow - at is >= 50 and <= 70 && battery == 90 &&
                CountUntil(tools, Math.Max(at, a.FirstGcdSeconds), nextWindow - QueenLead, a.GcdSeconds) == 100)
            {
                battery = 0;
                oddUsed = true;
                odd++;
            }

            if (at >= Math.Max(0, nextWindow - QueenLead))
            {
                windows++;
                lastAbsolute = combatElapsed + nextWindow;
                if (battery == 100)
                {
                    full++;
                    battery = 0;
                }
                nextWindow += BurstInterval;
                oddUsed = false;
                if (nextWindow > limit)
                    break;
            }

            if (at >= a.FirstGcdSeconds)
                battery = Math.Min(100, battery + tools.Advance(at));
            var nextSlot = at < a.FirstGcdSeconds ? a.FirstGcdSeconds : at + a.GcdSeconds;
            // Evaluate the final burst gate even if the GCD grid ends between the last two markers.
            at = Math.Min(nextSlot, finalSlot);
            if (at == finalSlot && nextWindow > finalSlot + QueenLead) break;
        }

        return new(true, windows, full, odd, firstAbsolute, lastAbsolute);
    }

    private static bool TryReadClock(XaiverBatteryInputs a, out float next)
    {
        next = a.NextBurstSeconds.GetValueOrDefault(float.NaN);
        return float.IsFinite(next) && next is >= 0 and <= BurstInterval &&
            float.IsFinite(a.GcdSeconds) && a.GcdSeconds is >= 1.9f and <= 3.5f &&
            float.IsFinite(a.FirstGcdSeconds) && a.FirstGcdSeconds is >= 0 and <= 15;
    }

    private static int CountUntil(ToolTimeline tools, float first, float horizon, float gcd)
    {
        var gained = 0;
        for (var at = first; at <= horizon; at += gcd)
        {
            gained += tools.Advance(at);
            if (gained >= 100) return 100;
        }
        return gained;
    }

    private struct ToolTimeline
    {
        private float air, saw, drill, expiringExcavator;
        private readonly bool hasExcavator, hasCombo;
        private int combo;

        public ToolTimeline(XaiverBatteryInputs a)
        {
            air = ReadyAt(a.AirAnchorReady);
            saw = ReadyAt(a.ChainSawReady);
            drill = ReadyAt(a.DrillReady);
            hasExcavator = a.CanFollowWithExcavator;
            hasCombo = a.CanBuildCombo;
            expiringExcavator = hasExcavator && float.IsFinite(a.ExcavatorProcSeconds) &&
                a.ExcavatorProcSeconds is > 0 and <= 31 ? a.ExcavatorProcSeconds : -1;
            combo = Math.Clamp(a.ComboStep, 0, 2);
        }

        public int Advance(float at)
        {
            if (expiringExcavator >= at)
            {
                expiringExcavator = -1;
                return 20;
            }
            if (at >= air)
            {
                air = at + 40;
                return 20;
            }
            if (at >= saw)
            {
                saw = at + 60;
                if (hasExcavator) expiringExcavator = at + 30;
                return 20;
            }
            if (at >= drill)
            {
                drill = at + 20;
                return 0;
            }
            if (hasCombo && ++combo == 3)
            {
                combo = 0;
                return 10;
            }
            return 0;
        }

        private static float ReadyAt(float? when) => when is float time && float.IsFinite(time) && time is >= 0 and <= 120
            ? time : float.PositiveInfinity;
    }

    public static bool IsOddMinuteQueen(XaiverBurstForecast window, int observedBattery, XaiverBatteryPlan plan) =>
        observedBattery == 90 && window.Phase == XaiverBurstPhase.Building &&
        window.SecondsToWindow is >= 50 and <= 70 && plan.CanRebuild;

    public static bool ShouldFillBeforeQueen(XaiverBurstForecast window, int observedBattery) =>
        observedBattery is >= 50 and < 100 &&
        (window.Phase == XaiverBurstPhase.Ready ||
         (window.SecondsToWindow is > 0 and <= 12 && window.Phase is (XaiverBurstPhase.Preparing or XaiverBurstPhase.Building)));

    public static bool RecastFinishesBeforeNextGcd(float remaining, float secondsUntilGcd) =>
        float.IsFinite(remaining) && remaining >= 0 &&
        float.IsFinite(secondsUntilGcd) && secondsUntilGcd is > 0 and <= 5 &&
        remaining <= secondsUntilGcd;

    // A real overcap is separate from spending speculatively to align the next window.
    // Inside the final setup, let the known +20 finish a 90 Battery Queen at 100 first.
    public static bool ShouldSpendBeforeOverflow(XaiverBurstForecast window, int observedBattery,
        XaiverBatteryPlan plan) =>
        plan.FirstOverflow > 0 && (observedBattery == 100 ||
            observedBattery == 90 && window.Phase is not (XaiverBurstPhase.Ready or XaiverBurstPhase.Active) &&
            window.SecondsToWindow is not (>= 0 and <= 12));

    public static bool QueenTakesNextLegalWeave(XaiverBurstForecast window, int observedBattery,
        XaiverBatteryPlan plan) =>
        ShouldSpendBeforeOverflow(window, observedBattery, plan) ||
        IsOddMinuteQueen(window, observedBattery, plan) ||
        observedBattery == 100 && (window.Phase is XaiverBurstPhase.Ready or XaiverBurstPhase.Active ||
            window.Phase == XaiverBurstPhase.Preparing && window.SecondsToWindow is > 0 and <= 6);
}
