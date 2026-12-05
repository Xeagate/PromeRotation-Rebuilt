namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent WarriorGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Gauge >= 50 || state.FreeGaugeSpender)
            return SelectMode(state, ready, XaiverTankIntent.BeastSingleSpender, XaiverTankIntent.BeastAreaSpender);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent WarriorOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.HasTarget && state.BurstWindow && ready.Contains(XaiverTankIntent.InnerRelease))
            return XaiverTankIntent.InnerRelease;
        if (state.HasTarget && state.InfuriateAtCap && state.GaugeCapacity - state.Gauge >= 50 && !state.FreeGaugeSpender && ready.Contains(XaiverTankIntent.Infuriate))
            return XaiverTankIntent.Infuriate;
        return XaiverTankIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildWARRotation() => Job(
        21, "WAR", XaiverPveAdapterKind.Tank, 3,
        ["Heavy Swing","Maim","Storm's Path","Storm's Eye","Overpower","Mythril Tempest","Tomahawk","Inner Beast","Fell Cleave",
         "Steel Cyclone","Decimate","Inner Chaos","Chaotic Cyclone","Berserk","Inner Release","Infuriate","Upheaval","Orogeny",
         "Primal Rend","Primal Ruination","Primal Wrath"], XaiverPvpPractice.BuildWARPvP(), XaiverTankJob.Warrior);
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildWARPvP() => new(
        Job("Primal Rend", "Primal Ruination", "Blota", "Bloodwhetting", "Heavy Swing",
            Focus.Intercept, "練習用牽制準備崩裂後的爆發，不把兩段一起耗在防禦上。", delay: 1, safety: 70),
        new("鬥志", "原初的崩裂後續", 65, 50, 21, Slot.Gcd, Slot.Gcd, Slot.Ogcd));
}

#endregion
