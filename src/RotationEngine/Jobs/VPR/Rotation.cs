namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent ViperGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.PrimaryResource >= 50 || state.FreeReawaken)
            return FirstReady(ready, XaiverMeleeIntent.ReawakenFollowUp, XaiverMeleeIntent.Reawaken);
        return FirstReady(ready, XaiverMeleeIntent.ReawakenFollowUp);
    }

    private static XaiverMeleeIntent ViperOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.BurstWindow && !state.FreeReawaken)
            return FirstReady(ready, XaiverMeleeIntent.SerpentsIre);
        return XaiverMeleeIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildVPRRotation() => Job(
        41, "VPR", XaiverPveAdapterKind.Melee, 41,
        ["Steel Fangs","Reaving Fangs","Hunter's Sting","Swiftskin's Sting","Flanksting Strike","Flanksbane Fang","Hindsting Strike","Hindsbane Fang",
            "Steel Maw","Reaving Maw","Hunter's Bite","Swiftskin's Bite","Jagged Maw","Bloodied Maw",
            "Vicewinder","Vicepit","Hunter's Coil","Swiftskin's Coil","Hunter's Den","Swiftskin's Den","Uncoiled Fury",
            "Twinfang","Twinblood","Twinfang Bite","Twinblood Bite","Twinfang Thresh","Twinblood Thresh","Uncoiled Twinfang","Uncoiled Twinblood",
            "Writhing Snap","Reawaken","First Generation","Second Generation","Third Generation","Fourth Generation","Ouroboros","Serpent's Ire",
            "Death Rattle","Last Lash","First Legacy","Second Legacy","Third Legacy","Fourth Legacy","Serpent's Tail"], XaiverPvpPractice.BuildVPRPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildVPRPvP() => new(
        Job("Uncoiled Fury", "Uncoiled Twinfang", "Sanguine Feast", "Bloodbath", "Steel Fangs",
            Focus.Chain, "飛蛇後續就緒優先銜接，不拿它填掉防禦回合。", delay: 1, safety: 67, reuse: 6),
        new("蛇魂", "飛蛇後續就緒", 60, 50, 22, Slot.Gcd, Slot.Ogcd, Slot.Ogcd),
        [new("Uncoiled Twinblood", XaiverPvpPracticeKind.Finisher, 2, Slot.Ogcd, IgnoresGuard: true)]);
}

#endregion
