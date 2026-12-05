namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildSGEPvP() => new(
        Job("Eukrasia", "Eukrasian Dosis III", "Phlegma III", "Kardia", "Dosis III",
            Focus.Chain, "先均衡，再用相應的均衡法術，別跳過準備步驟。", delay: 1, safety: 76),
        new("均衡能量", "均衡生效", 55, 40, 17, Slot.Ogcd, Slot.Gcd, Slot.Gcd));
}
