namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildDNCPvP() => new(
        Job("Honing Dance", "Honing Ovation", "Starfall Dance", "Curing Waltz", "Cascade",
            Focus.Stabilize, "刃舞先累積演練節奏，再選結束技；承壓時可優先保命。", delay: 2, safety: 78),
        new("舞步能量", "刃舞終結就緒", 60, 45, 19, Slot.Gcd, Slot.Gcd, Slot.Gcd));
}
