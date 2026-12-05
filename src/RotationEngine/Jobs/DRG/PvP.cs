namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildDRGPvP() => new(
        Job("Geirskogul", "Nastrond", "Horrid Roar", "Elusive Jump", "Raiden Thrust",
            Focus.Intercept, "即將受壓時可視情境先拉開，保持後續出手空間。", delay: 1, safety: 73),
        new("龍血", "紅龍血持續中", 60, 45, 17, Slot.Ogcd, Slot.Ogcd, Slot.Ogcd));
}
