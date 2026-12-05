namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent DarkKnightGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Gauge >= 50 || state.FreeGaugeSpender)
            return SelectMode(state, ready, XaiverTankIntent.Bloodspiller, XaiverTankIntent.Quietus);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent DarkKnightOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.SelfMitigationNeeded && state.Mp >= 3000 && ready.Contains(XaiverTankIntent.TheBlackestNight))
            return XaiverTankIntent.TheBlackestNight;
        if (state.HasTarget && (state.DarkArts || state.Mp - state.ReservedMp >= 3000))
            return SelectMode(state, ready, XaiverTankIntent.Edge, XaiverTankIntent.Flood);
        return XaiverTankIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildDRKRotation() => Job(
        32, "DRK", XaiverPveAdapterKind.Tank, 32,
        ["Hard Slash","Syphon Strike","Souleater","Unleash","Stalwart Soul","Bloodspiller","Quietus","Scarlet Delirium",
         "Comeuppance","Torcleaver","Impalement","Flood of Darkness","Flood of Shadow","Edge of Darkness","Edge of Shadow",
         "Blood Weapon","Delirium","Carve and Spit","Abyssal Drain","Living Shadow","Disesteem","Shadowbringer",
         "Salted Earth","Salt and Darkness","Unmend"], XaiverPvpPractice.BuildDRKPvP(), XaiverTankJob.DarkKnight);
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildDRKPvP() => new(
        Job("Salted Earth", "Salt and Darkness", "Plunge", "The Blackest Night", "Hard Slash",
            Focus.Stabilize, "先處理承壓，再考慮腐穢大地的後續。", delay: 1, safety: 79),
        new("暗血", "腐穢大地持續中", 55, 40, 16, Slot.Ogcd, Slot.Ogcd, Slot.Ogcd));
}

#endregion
