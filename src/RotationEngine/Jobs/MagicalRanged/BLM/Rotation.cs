namespace XaiverRotation.Engine;

#region PvE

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

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildBLMRotation() => Job(
        25, "BLM", XaiverPveAdapterKind.Caster, 7,
        ["Fire","Fire III","Fire IV","High Fire II","Fire II","Blizzard","Blizzard III","Blizzard IV","Blizzard II","High Blizzard II",
            "Freeze","Despair","Flare","Flare Star","Foul","Xenoglossy","Paradox","Transpose","Amplifier","Ley Lines","Triplecast","Manafont","Scathe","Thunder","Thunder II","Thunder III","Thunder IV","High Thunder","High Thunder II"], XaiverPvpPractice.BuildBLMPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildBLMPvP() => new(
        Job("Fire", "Fire III", "Lethargy", "Guard", "Blizzard",
            Focus.Chain, "火炎先開啟星極火，才接爆炎；火星不屬於這段基本連段。", delay: 1, safety: 74),
        new("火焰魔力", "星極火", 60, 50, 24, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [new("Fire IV", XaiverPvpPracticeKind.Finisher, 2)]);
}

#endregion
