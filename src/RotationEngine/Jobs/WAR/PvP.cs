namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildWARPvP() => new(
        Job("Primal Rend", "Primal Ruination", "Blota", "Bloodwhetting", "Heavy Swing",
            Focus.Intercept, "練習用牽制準備崩裂後的爆發，不把兩段一起耗在防禦上。", delay: 1, safety: 70),
        new("鬥志", "原初的崩裂後續", 65, 50, 21, Slot.Gcd, Slot.Gcd, Slot.Ogcd));
}
