namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildSMNPvP() => new(
        Job("Crimson Cyclone", "Crimson Strike", "Slipstream", "Radiant Aegis", "Ruin III",
            Focus.Intercept, "把接技和施壓窗口分開；沒準備好時用基本法術銜接。", delay: 1, safety: 75),
        new("以太", "深紅接技就緒", 60, 45, 18, Slot.Gcd, Slot.Gcd, Slot.Gcd));
}
