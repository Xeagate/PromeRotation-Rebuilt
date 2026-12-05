namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent PaladinGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Mp >= 1000)
            return SelectMode(state, ready, XaiverTankIntent.HolySpirit, XaiverTankIntent.HolyCircle);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent PaladinOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.SelfMitigationNeeded && state.Gauge >= 50 && ready.Contains(XaiverTankIntent.Sheltron))
            return XaiverTankIntent.Sheltron;
        return XaiverTankIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildPLDRotation() => Job(
        19, "PLD", XaiverPveAdapterKind.Tank, 1,
        ["Fast Blade","Riot Blade","Rage of Halone","Royal Authority","Total Eclipse","Prominence","Shield Lob",
         "Holy Spirit","Holy Circle","Confiteor","Blade of Faith","Blade of Truth","Blade of Valor",
         "Atonement","Supplication","Sepulchre","Goring Blade","Fight or Flight","Requiescat","Imperator","Blade of Honor",
         "Circle of Scorn","Spirits Within","Expiacion"], XaiverPvpPractice.BuildPLDPvP(), XaiverTankJob.Paladin);
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildPLDPvP() => new(
        Job("Imperator", "Confiteor", "Shield Smite", "Holy Sheltron", "Fast Blade",
            Focus.Stabilize, "注意防守與悔罪就緒的接技窗口。", delay: 1, safety: 76),
        new("誓約", "悔罪就緒", 60, 45, 18, Slot.Gcd, Slot.Gcd, Slot.Ogcd));
}

#endregion
