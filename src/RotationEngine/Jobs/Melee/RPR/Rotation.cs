namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent ReaperGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        return FirstReady(ready, XaiverMeleeIntent.ShroudFollowUp);
    }

    private static XaiverMeleeIntent ReaperOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if ((state.SecondaryResource >= 50 || state.FreeEnshroud) && (state.BurstWindow || state.SecondaryResource == 100) && ready.Contains(XaiverMeleeIntent.Enshroud))
            return XaiverMeleeIntent.Enshroud;
        if (state.PrimaryResource >= 50)
            return Mode(state, XaiverMeleeIntent.BloodStalk, XaiverMeleeIntent.GrimSwathe);
        return XaiverMeleeIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildRPRRotation() => Job(
        39, "RPR", XaiverPveAdapterKind.Melee, 39,
        ["Slice","Waxing Slice","Infernal Slice","Spinning Scythe","Nightmare Scythe","Shadow of Death","Whorl of Death",
            "Soul Slice","Soul Scythe","Gibbet","Gallows","Guillotine","Executioner's Gibbet","Executioner's Gallows","Executioner's Guillotine","Blood Stalk","Unveiled Gibbet","Unveiled Gallows","Grim Swathe","Gluttony",
            "Enshroud","Void Reaping","Cross Reaping","Grim Reaping","Communio","Arcane Circle","Lemure's Slice","Lemure's Scythe","Plentiful Harvest","Sacrificium","Perfectio","Soulsow","Harvest Moon","Harpe"], XaiverPvpPractice.BuildRPRPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildRPRPvP() => new(
        Job("Grim Swathe", "Executioner's Guillotine", "Death Warrant", "Arcane Crest", "Slice",
            Focus.Chain, "夜遊魂切割開啟處刑人斷頭台；死亡令狀不會解鎖大靈魂現。", delay: 1, safety: 71),
        new("靈魂", "處刑人斷頭台就緒", 60, 50, 21, Slot.Ogcd, Slot.Gcd, Slot.Ogcd));
}

#endregion
