namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildPCTPvP() => new(
        Job("Subtractive Palette", "Comet in Black", "Comet", "Tempera Coat", "Fire in Red",
            Focus.Chain, "練習確認減色後的後續狀態，保留自身護盾處理壓力。", delay: 1, safety: 77),
        new("調色能量", "減色混合中", 60, 50, 22, Slot.Ogcd, Slot.Gcd, Slot.Gcd));
}
