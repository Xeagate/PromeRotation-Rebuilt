namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildWHMPvP() => new(
        Job("Seraph Strike", "Glare IV", "Miracle of Nature", "Aquaveil", "Glare III",
            Focus.Stabilize, "承壓時先留意水流幕；後續攻擊不能取代保命。", delay: 1, safety: 81),
        new("治癒能量", "強化閃耀就緒", 60, 45, 18, Slot.Ogcd, Slot.Gcd, Slot.Ogcd));
}
