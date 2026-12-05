namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildMNKPvP() => new(
        Job("Leaping Opo", "Rising Raptor", "Demolish", "Guard", "Dragon Kick",
            Focus.Chain, "以連段銜接為主，先完成短窗口的後續。", delay: 1, safety: 66),
        new("鬥氣", "身形連段中", 55, 35, 19, Slot.Gcd, Slot.Gcd, Slot.Gcd));
}
