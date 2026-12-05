namespace XaiverRotation.Engine;

public static partial class XaiverCasterRotation
{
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
}

public static partial class XaiverCasterLivePolicy
{
    // Odd-minute stacks can carry forward if the next refill and Searing window still align.
    // Once the refill is ready, held stacks block it. Spend instead of waiting on a future buff.
    public static bool ShouldPoolSummonerAetherflow(float? refillCooldown, float? searingCooldown,
        long searingReadyMilliseconds, float partyBuffSeconds)
    {
        if (!float.IsFinite(partyBuffSeconds) || partyBuffSeconds > 0 ||
            refillCooldown is not float refill || !float.IsFinite(refill) || refill is <= 0 or > 62 ||
            searingCooldown is not float searing || !float.IsFinite(searing) || searing is < 0 or > 61)
            return false;
        if (searing == 0)
            return searingReadyMilliseconds is >= 0 and < 6000;
        if (searing <= XaiverBurstWindow.PreparationSeconds)
            return true;
        return refill > 5 && searing <= refill + XaiverBurstWindow.PreparationSeconds;
    }
}
