namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildBLMPvP() => new(
        Job("Fire", "Fire III", "Lethargy", "Guard", "Blizzard",
            Focus.Chain, "火炎先開啟星極火，才接爆炎；火星不屬於這段基本連段。", delay: 1, safety: 74),
        new("火焰魔力", "星極火", 60, 50, 24, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [new("Fire IV", XaiverPvpPracticeKind.Finisher, 2)]);
}
