namespace PromeRotation.Rebuilt.Engine;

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
public static class XaiverCasterRotation
{
    public static XaiverCasterPlan EvaluateBlackMage(
        XaiverCasterState state, int polyglot, int capacity, bool astralFire)
    {
        ValidateGauge(polyglot, capacity);
        ValidateGauge(capacity, 3);
        if (!CanEvaluate(state)) return default;
        var spend = polyglot > 0 && (polyglot == capacity || state.BurstWindow);
        var spender = Mode(state, XaiverCasterIntent.Xenoglossy, XaiverCasterIntent.Foul);
        var phase = astralFire ? XaiverCasterIntent.FirePhaseSpell : XaiverCasterIntent.IcePhaseSpell;
        var gcd = spend && spender != XaiverCasterIntent.None ? spender : FirstReady(state, phase);
        var offGcd = capacity > polyglot ? FirstReady(state, XaiverCasterIntent.Amplifier) : XaiverCasterIntent.None;
        return Finish(state, gcd, offGcd);
    }

    public static XaiverCasterPlan EvaluateSummoner(XaiverCasterState state, int aetherflow)
    {
        ValidateGauge(aetherflow, 2);
        if (!CanEvaluate(state)) return default;
        var gcd = FirstReady(state, XaiverCasterIntent.DemiSummon,
            XaiverCasterIntent.ElementalSpell, XaiverCasterIntent.ElementalSummon);
        var offGcd = aetherflow > 0
            ? Mode(state, XaiverCasterIntent.Fester, XaiverCasterIntent.Painflare)
            : Mode(state, XaiverCasterIntent.EnergyDrain, XaiverCasterIntent.EnergySiphon);
        return Finish(state, gcd, offGcd);
    }

    public static XaiverCasterPlan EvaluateRedMage(
        XaiverCasterState state, int whiteMana, int blackMana, int manaStacks)
    {
        ValidateGauge(whiteMana, 100);
        ValidateGauge(blackMana, 100);
        ValidateGauge(manaStacks, 3);
        if (!CanEvaluate(state)) return default;

        var gcd = FirstReady(state, XaiverCasterIntent.ScorchOrResolution);
        if (gcd == XaiverCasterIntent.None && manaStacks == 3)
            gcd = whiteMana >= blackMana ? FirstReady(state, XaiverCasterIntent.Verflare, XaiverCasterIntent.Verholy)
                : FirstReady(state, XaiverCasterIntent.Verholy, XaiverCasterIntent.Verflare);
        if (gcd == XaiverCasterIntent.None && Math.Min(whiteMana, blackMana) >= 15 && manaStacks is 1 or 2)
            gcd = FirstReady(state, XaiverCasterIntent.MeleeFollowUp);
        if (gcd == XaiverCasterIntent.None && manaStacks == 0 && Math.Min(whiteMana, blackMana) >= 50)
            gcd = Mode(state, XaiverCasterIntent.MeleeStarter, XaiverCasterIntent.AreaMeleeStarter);

        return Finish(state, gcd, state.BurstWindow ? FirstReady(state, XaiverCasterIntent.Embolden) : default);
    }

    public static XaiverCasterPlan EvaluatePictomancer(XaiverCasterState state,
        int palette, int whitePaint, bool blackPaint, bool monochrome, bool freeSubtractivePalette)
    {
        ValidateGauge(palette, 100);
        ValidateGauge(whitePaint, 5);
        if (!CanEvaluate(state)) return default;
        var gcd = blackPaint && monochrome ? FirstReady(state, XaiverCasterIntent.CometInBlack)
            : whitePaint == 5 && !monochrome ? FirstReady(state, XaiverCasterIntent.HolyInWhite) : default;
        var offGcd = state.BurstWindow ? FirstReady(state, XaiverCasterIntent.StarryMuse) : default;
        if (offGcd == XaiverCasterIntent.None && !monochrome && (palette >= 50 || freeSubtractivePalette))
            offGcd = FirstReady(state, XaiverCasterIntent.SubtractivePalette);
        return Finish(state, gcd, offGcd);
    }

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
