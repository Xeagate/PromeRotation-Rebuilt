namespace XaiverRotation.Engine;

public static partial class XaiverHealerRotation
{
    private static XaiverHealerIntent HealWHM(XaiverHealerState state, bool partyHeal)
    {
        if (!partyHeal)
            return XaiverHealerIntent.Tetragrammaton;
        if (partyHeal)
            return XaiverHealerIntent.Assize;
        return XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent WeaveWHM(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready, bool resourceCapped)
    {
        if (state.HasEnemy && state.BurstWindow && ready.Contains(XaiverHealerIntent.PresenceOfMind))
            return XaiverHealerIntent.PresenceOfMind;
        return XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent LilyWHM(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready, bool partyHeal)
    {
        var lily = partyHeal ? XaiverHealerIntent.AfflatusRapture : XaiverHealerIntent.AfflatusSolace;
        return state.Resource > 0 && ready.Contains(lily) ? lily : XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent DamageWHM(IReadOnlySet<XaiverHealerIntent> ready) =>
        ready.Contains(XaiverHealerIntent.AfflatusMisery) ? XaiverHealerIntent.AfflatusMisery : XaiverHealerIntent.None;
}
