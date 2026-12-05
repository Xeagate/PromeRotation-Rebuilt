namespace XaiverRotation.Engine;

public static partial class XaiverCasterRotation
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
}
