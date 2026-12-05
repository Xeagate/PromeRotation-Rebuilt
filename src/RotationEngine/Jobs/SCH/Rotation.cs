namespace XaiverRotation.Engine;

#region PvE

public static partial class XaiverHealerRotation
{
    private static XaiverHealerIntent HealSCH(XaiverHealerState state, bool partyHeal)
    {
        if (!partyHeal && state.Resource > 0)
            return XaiverHealerIntent.Lustrate;
        if (partyHeal && state.Resource > 0)
            return XaiverHealerIntent.Indomitability;
        return XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent WeaveSCH(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready, bool resourceCapped)
    {
        if (state.Resource == 0 && ready.Contains(XaiverHealerIntent.Aetherflow))
            return XaiverHealerIntent.Aetherflow;
        if (state.HasEnemy && state.BurstWindow && ready.Contains(XaiverHealerIntent.ChainStratagem))
            return XaiverHealerIntent.ChainStratagem;
        if (state.HasEnemy && resourceCapped && ready.Contains(XaiverHealerIntent.EnergyDrain))
            return XaiverHealerIntent.EnergyDrain;
        return XaiverHealerIntent.None;
    }
}

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildSCHRotation() => Job(
        28, "SCH", XaiverPveAdapterKind.Healer, 28,
        ["Ruin","Summon Eos","Broil","Broil II","Broil III","Broil IV","Ruin II","Art of War","Art of War II",
            "Physick","Adloquium","Succor","Concitation","Lustrate","Indomitability","Aetherflow","Energy Drain",
            "Chain Stratagem","Baneful Impaction","Bio","Bio II","Biolysis","Lucid Dreaming"], XaiverPvpPractice.BuildSCHPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildSCHPvP() => new(
        Job("Biolysis", "Deployment Tactics", "Chain Stratagem", "Adloquium", "Broil IV",
            Focus.Stabilize, "練習權衡鼓舞與蠱毒的展開時機。", delay: 1, safety: 79),
        new("戰術靈氣", "蠱毒可展開", 55, 35, 14, Slot.Gcd, Slot.Ogcd, Slot.Ogcd));
}

#endregion
