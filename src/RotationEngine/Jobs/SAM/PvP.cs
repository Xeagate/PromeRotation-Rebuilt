namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildSAMPvP() => new(
        Job("Ogi Namikiri", "Kaeshi: Namikiri", "Mineuchi", "Hissatsu: Chiten", "Yukikaze",
            Focus.Intercept, "收招和牽制衝突時，練習看情境決定優先順序。", delay: 1, safety: 72),
        new("劍意", "返技就緒", 65, 50, 18, Slot.Gcd, Slot.Gcd, Slot.Ogcd));
}
