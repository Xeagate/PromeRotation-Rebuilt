namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildPLDPvP() => new(
        Job("Imperator", "Confiteor", "Shield Smite", "Holy Sheltron", "Fast Blade",
            Focus.Stabilize, "注意防守與悔罪就緒的接技窗口。", delay: 1, safety: 76),
        new("誓約", "悔罪就緒", 60, 45, 18, Slot.Gcd, Slot.Gcd, Slot.Ogcd));
}
