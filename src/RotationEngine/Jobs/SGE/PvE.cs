namespace XaiverRotation.Engine;

public static partial class XaiverHealerRotation
{
    private static XaiverHealerIntent HealSGE(XaiverHealerState state, bool partyHeal)
    {
        if (!partyHeal && state.Resource > 0)
            return XaiverHealerIntent.Druochole;
        if (partyHeal && state.Resource > 0)
            return XaiverHealerIntent.Ixochole;
        return XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent WeaveSGE(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready, bool resourceCapped)
    {
        if (state.Resource == 0 && ready.Contains(XaiverHealerIntent.Rhizomata))
            return XaiverHealerIntent.Rhizomata;
        return XaiverHealerIntent.None;
    }

    private static XaiverHealerIntent DamageSGE(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready, bool mpBelowReserve)
    {
        if (state.BurstWindow && !mpBelowReserve && ready.Contains(XaiverHealerIntent.Phlegma))
            return XaiverHealerIntent.Phlegma;
        if (state.Addersting > 0 && (state.AreaDamageMode || mpBelowReserve) && ready.Contains(XaiverHealerIntent.Toxikon))
            return XaiverHealerIntent.Toxikon;
        return XaiverHealerIntent.None;
    }
}

/// <summary>Distinguishes a confirmed plugin preparation from the player's manual one.</summary>
public sealed class XaiverSagePreparation
{
    private long? confirmBy;
    public bool AwaitingConfirmation => confirmBy.HasValue;
    public bool OwnsPreparation { get; private set; }

    public void Submitted(long now)
    {
        OwnsPreparation = false;
        confirmBy = now + 4_000;
    }

    public void Observe(long now, bool active)
    {
        if (confirmBy is { } deadline)
        {
            if (now >= deadline) confirmBy = null;
            else if (active)
            {
                OwnsPreparation = true;
                confirmBy = null;
            }
        }
        if (!active) OwnsPreparation = false;
    }

    public void Reset()
    {
        confirmBy = null;
        OwnsPreparation = false;
    }
}
