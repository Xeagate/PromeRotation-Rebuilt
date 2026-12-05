namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildVPRPvP() => new(
        Job("Uncoiled Fury", "Uncoiled Twinfang", "Sanguine Feast", "Bloodbath", "Steel Fangs",
            Focus.Chain, "飛蛇後續就緒優先銜接，不拿它填掉防禦回合。", delay: 1, safety: 67, reuse: 6),
        new("蛇魂", "飛蛇後續就緒", 60, 50, 22, Slot.Gcd, Slot.Ogcd, Slot.Ogcd),
        [new("Uncoiled Twinblood", XaiverPvpPracticeKind.Finisher, 2, Slot.Ogcd, IgnoresGuard: true)]);
}
