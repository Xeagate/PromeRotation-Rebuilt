namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildASTPvP() => new(
        Job("Macrocosmos", "Microcosmos", "Gravity II", "Aspected Benefic", "Fall Malefic",
            Focus.Stabilize, "先保命，再依情境銜接大宇宙與小宇宙。", delay: 2, safety: 83),
        new("星力", "大宇宙持續中", 60, 50, 16, Slot.Gcd, Slot.Ogcd, Slot.Gcd));
}
