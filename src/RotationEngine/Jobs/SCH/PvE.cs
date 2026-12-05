namespace XaiverRotation.Engine;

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
