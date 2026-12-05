namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildRDMPvP() => new(
        Job("Enchanted Riposte", "Enchanted Zwerchhau", "Vice of Thorns", "Forte", "Jolt III",
            Focus.Chain, "近戰變招中先接完可用後續，避免重新起手蓋掉窗口。", delay: 1, safety: 73),
        new("雙色魔元", "魔法劍連段中", 65, 50, 23, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [new("Enchanted Redoublement", XaiverPvpPracticeKind.Finisher, 2, IgnoresGuard: true),
         new("Scorch", XaiverPvpPracticeKind.Finale, 2)]);
}
