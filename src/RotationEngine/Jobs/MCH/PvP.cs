namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildMCHPvP() => new(
        Job("Analysis", "Drill", "Air Anchor", "Guard", "Blast Charge",
            Focus.Chain, "分析前先確認後續鑽頭來得及接，不在防禦時空耗起手。", delay: 1, safety: 72, reuse: 6),
        new("熱量", "分析生效", 55, 50, 23, Slot.Ogcd, Slot.Gcd, Slot.Gcd));
}
