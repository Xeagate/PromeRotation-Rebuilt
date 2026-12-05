namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildNINPvP() => new(
        Job("Three Mudra", "Hyosho Ranryu", "Forked Raiju", "Huton", "Spinning Edge",
            Focus.Intercept, "在適合的時機先牽制，再用三印起手；延誤不能重複消耗窗口。", delay: 1, safety: 68),
        new("印能", "強化忍術就緒", 65, 50, 20, Slot.Ogcd, Slot.Gcd, Slot.Gcd));
}
