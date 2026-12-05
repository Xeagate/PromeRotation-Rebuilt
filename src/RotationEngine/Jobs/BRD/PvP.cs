namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildBRDPvP() => new(
        Job("Apex Arrow", "Blast Arrow", "Silent Nocturne", "The Warden's Paean", "Powerful Shot",
            Focus.Intercept, "先看有沒有干擾機會，再銜接絕峰箭的後續。", delay: 1, safety: 75),
        new("靈魂之聲", "爆破箭就緒", 65, 50, 20, Slot.Gcd, Slot.Gcd, Slot.Ogcd));
}
