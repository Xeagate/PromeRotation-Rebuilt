namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildSCHPvP() => new(
        Job("Biolysis", "Deployment Tactics", "Chain Stratagem", "Adloquium", "Broil IV",
            Focus.Stabilize, "練習權衡鼓舞與蠱毒的展開時機。", delay: 1, safety: 79),
        new("戰術靈氣", "蠱毒可展開", 55, 35, 14, Slot.Gcd, Slot.Ogcd, Slot.Ogcd));
}
