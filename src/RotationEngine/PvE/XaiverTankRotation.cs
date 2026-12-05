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
public static partial class XaiverTankRotation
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
                XaiverTankJob.Paladin => PaladinGcd(state, ready),
                XaiverTankJob.Warrior => WarriorGcd(state, ready),
                XaiverTankJob.DarkKnight => DarkKnightGcd(state, ready),
                XaiverTankJob.Gunbreaker => GunbreakerGcd(state, ready),
                _ => XaiverTankIntent.None
            };
            if (gcd == XaiverTankIntent.None)
                gcd = SelectMode(state, ready, XaiverTankIntent.SingleCombo, XaiverTankIntent.AreaCombo);
        }

        if (state.CanWeave)
        {
            offGcd = state.Job switch
            {
                XaiverTankJob.Paladin => PaladinOffGcd(state, ready),
                XaiverTankJob.Warrior => WarriorOffGcd(state, ready),
                XaiverTankJob.DarkKnight => DarkKnightOffGcd(state, ready),
                XaiverTankJob.Gunbreaker => GunbreakerOffGcd(state, ready),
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
