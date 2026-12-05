namespace XaiverRotation.Engine;

public static partial class XaiverHealerRotation
{
    private static XaiverHealerIntent HealAST(XaiverHealerState state, bool partyHeal)
    {
        if (!partyHeal)
            return XaiverHealerIntent.EssentialDignity;
        if (partyHeal)
            return XaiverHealerIntent.CelestialOpposition;
        return XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent WeaveAST(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready, bool resourceCapped)
    {
        if (state.HasEnemy && state.BurstWindow && ready.Contains(XaiverHealerIntent.Divination))
            return XaiverHealerIntent.Divination;
        return XaiverHealerIntent.None;
    }
}
