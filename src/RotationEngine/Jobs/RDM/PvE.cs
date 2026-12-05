namespace XaiverRotation.Engine;

public static partial class XaiverCasterRotation
{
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
}
