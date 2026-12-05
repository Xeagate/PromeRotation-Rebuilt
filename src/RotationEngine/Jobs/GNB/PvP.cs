namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildGNBPvP() => new(
        Job("Gnashing Fang", "Savage Claw", "Rough Divide", "Heart of Corundum", "Keen Edge",
            Focus.Chain, "烈牙開始後先完成可用連段，不任意改選其他技。", delay: 1, safety: 69),
        new("彈匣", "烈牙連段中", 55, 50, 25, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [new("Wicked Talon", XaiverPvpPracticeKind.Finisher, 2)]);
}
