namespace XaiverRotation.Engine;

public enum XaiverCasterIntent
{
    None, SingleFiller, AreaFiller,
    Xenoglossy, Foul, FirePhaseSpell, IcePhaseSpell, Amplifier,
    DemiSummon, ElementalSummon, ElementalSpell, EnergyDrain, EnergySiphon, Fester, Painflare,
    MeleeStarter, AreaMeleeStarter, MeleeFollowUp, Verholy, Verflare, ScorchOrResolution, Embolden,
    CometInBlack, HolyInWhite, SubtractivePalette, StarryMuse
}

public sealed record XaiverCasterState(
    bool InCombat, bool HasTarget, bool AreaMode, bool GcdReady, bool CanWeave,
    bool BurstWindow, IReadOnlySet<XaiverCasterIntent> Ready)
{
    internal bool CanUse(XaiverCasterIntent action) => Ready.Contains(action);
}

public readonly record struct XaiverCasterPlan(XaiverCasterIntent Gcd, XaiverCasterIntent OffGcd);

/// <summary>Host-neutral caster decisions from level-adjusted, cast- and target-aware readiness.</summary>
public static partial class XaiverCasterRotation
{
    private static bool CanEvaluate(XaiverCasterState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(state.Ready);
        return state.InCombat && state.HasTarget;
    }

    private static XaiverCasterPlan Finish(XaiverCasterState state, XaiverCasterIntent gcd, XaiverCasterIntent offGcd)
    {
        if (gcd == XaiverCasterIntent.None)
            gcd = Mode(state, XaiverCasterIntent.SingleFiller, XaiverCasterIntent.AreaFiller);
        return new(state.GcdReady ? gcd : default, state.CanWeave ? offGcd : default);
    }

    private static XaiverCasterIntent Mode(XaiverCasterState state, XaiverCasterIntent single, XaiverCasterIntent area) =>
        state.AreaMode && state.CanUse(area) ? area : FirstReady(state, single);

    private static XaiverCasterIntent FirstReady(XaiverCasterState state, params XaiverCasterIntent[] candidates) =>
        Array.Find(candidates, state.CanUse);

    private static void ValidateGauge(int value, int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, maximum);
    }
}
