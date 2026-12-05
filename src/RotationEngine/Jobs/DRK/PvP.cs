namespace XaiverRotation.Engine;

public sealed partial class XaiverPvpPractice
{
    private static JobRules BuildDRKPvP() => new(
        Job("Salted Earth", "Salt and Darkness", "Plunge", "The Blackest Night", "Hard Slash",
            Focus.Stabilize, "先處理承壓，再考慮腐穢大地的後續。", delay: 1, safety: 79),
        new("暗血", "腐穢大地持續中", 55, 40, 16, Slot.Ogcd, Slot.Ogcd, Slot.Ogcd));
}
