namespace XaiverRotation.Engine;

public enum XaiverTankJob { Paladin, Warrior, DarkKnight, Gunbreaker }

public enum XaiverTankIntent
{
    None, SingleCombo, AreaCombo,
    HolySpirit, HolyCircle, Sheltron,
    BeastSingleSpender, BeastAreaSpender, InnerRelease, Infuriate,
    Bloodspiller, Quietus, Edge, Flood, TheBlackestNight,
    BurstStrike, FatedCircle, GnashingFang, DoubleDown, Continuation, NoMercy
}

public sealed record XaiverTankCombatState(
    XaiverTankJob Job, bool InCombat, bool HasTarget, bool AreaMode,
    bool GcdReady, bool CanWeave, bool BurstWindow, int Gauge, int GaugeCapacity,
    int Mp, int ReservedMp, bool FreeGaugeSpender, bool DarkArts,
    bool SelfMitigationNeeded, bool InfuriateAtCap,
    bool? GunbreakerCartridgePressure = null);

public sealed record XaiverTankPlan(XaiverTankIntent Gcd, XaiverTankIntent OffGcd);

/// <summary>Offline resource rules using caller-supplied readiness for adjusted actions.</summary>
public static class XaiverTankRotation
{
    public static XaiverTankPlan Evaluate(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ready);
        ArgumentOutOfRangeException.ThrowIfNegative(state.Gauge);
        ArgumentOutOfRangeException.ThrowIfNegative(state.GaugeCapacity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.Gauge, state.GaugeCapacity);
        ArgumentOutOfRangeException.ThrowIfNegative(state.Mp);
        ArgumentOutOfRangeException.ThrowIfNegative(state.ReservedMp);
        if (!Enum.IsDefined(state.Job))
            throw new ArgumentOutOfRangeException(nameof(state));
        if (!state.InCombat)
            return new(XaiverTankIntent.None, XaiverTankIntent.None);

        var gcd = XaiverTankIntent.None;
        var offGcd = XaiverTankIntent.None;
        if (state.GcdReady && state.HasTarget)
        {
            gcd = state.Job switch
            {
                XaiverTankJob.Paladin when state.Mp >= 1000 =>
                    SelectMode(state, ready, XaiverTankIntent.HolySpirit, XaiverTankIntent.HolyCircle),
                XaiverTankJob.Warrior when state.Gauge >= 50 || state.FreeGaugeSpender =>
                    SelectMode(state, ready, XaiverTankIntent.BeastSingleSpender, XaiverTankIntent.BeastAreaSpender),
                XaiverTankJob.DarkKnight when state.Gauge >= 50 || state.FreeGaugeSpender =>
                    SelectMode(state, ready, XaiverTankIntent.Bloodspiller, XaiverTankIntent.Quietus),
                XaiverTankJob.Gunbreaker when state.Gauge >= 2 && state.BurstWindow && ready.Contains(XaiverTankIntent.DoubleDown) =>
                    XaiverTankIntent.DoubleDown,
                XaiverTankJob.Gunbreaker when state.Gauge >= 1 && state.BurstWindow && ready.Contains(XaiverTankIntent.GnashingFang) =>
                    XaiverTankIntent.GnashingFang,
                XaiverTankJob.Gunbreaker when state.Gauge >= 1 && (state.BurstWindow || (state.GunbreakerCartridgePressure ?? (state.Gauge == state.GaugeCapacity))) =>
                    SelectMode(state, ready, XaiverTankIntent.BurstStrike, XaiverTankIntent.FatedCircle),
                _ => XaiverTankIntent.None
            };
            if (gcd == XaiverTankIntent.None)
                gcd = SelectMode(state, ready, XaiverTankIntent.SingleCombo, XaiverTankIntent.AreaCombo);
        }

        if (state.CanWeave)
        {
            offGcd = state.Job switch
            {
                XaiverTankJob.Paladin when state.SelfMitigationNeeded && state.Gauge >= 50 && ready.Contains(XaiverTankIntent.Sheltron) =>
                    XaiverTankIntent.Sheltron,
                XaiverTankJob.DarkKnight when state.SelfMitigationNeeded && state.Mp >= 3000 && ready.Contains(XaiverTankIntent.TheBlackestNight) =>
                    XaiverTankIntent.TheBlackestNight,
                XaiverTankJob.DarkKnight when state.HasTarget && (state.DarkArts || state.Mp - state.ReservedMp >= 3000) =>
                    SelectMode(state, ready, XaiverTankIntent.Edge, XaiverTankIntent.Flood),
                XaiverTankJob.Warrior when state.HasTarget && state.BurstWindow && ready.Contains(XaiverTankIntent.InnerRelease) =>
                    XaiverTankIntent.InnerRelease,
                XaiverTankJob.Warrior when state.HasTarget && state.InfuriateAtCap && state.GaugeCapacity - state.Gauge >= 50 &&
                                             !state.FreeGaugeSpender && ready.Contains(XaiverTankIntent.Infuriate) =>
                    XaiverTankIntent.Infuriate,
                XaiverTankJob.Gunbreaker when state.HasTarget && ready.Contains(XaiverTankIntent.Continuation) =>
                    XaiverTankIntent.Continuation,
                XaiverTankJob.Gunbreaker when state.HasTarget && state.BurstWindow && ready.Contains(XaiverTankIntent.NoMercy) =>
                    XaiverTankIntent.NoMercy,
                _ => XaiverTankIntent.None
            };
        }
        return new(gcd, offGcd);
    }

    private static XaiverTankIntent SelectMode(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready,
        XaiverTankIntent single, XaiverTankIntent area)
    {
        if (state.AreaMode && ready.Contains(area))
            return area;
        return ready.Contains(single) ? single : XaiverTankIntent.None;
    }
}
