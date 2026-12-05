namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildRPRPvP() => new(
        Job("Grim Swathe", "Executioner's Guillotine", "Death Warrant", "Arcane Crest", "Slice",
            Focus.Chain, "夜遊魂切割開啟處刑人斷頭台；死亡令狀不會解鎖大靈魂現。", delay: 1, safety: 71),
        new("靈魂", "處刑人斷頭台就緒", 60, 50, 21, Slot.Ogcd, Slot.Gcd, Slot.Ogcd));
}
