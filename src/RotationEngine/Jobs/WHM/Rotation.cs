namespace XaiverRotation.Engine;

#region PvE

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

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildWHMRotation() => Job(
        24, "WHM", XaiverPveAdapterKind.Healer, 6,
        ["Stone","Stone II","Stone III","Stone IV","Glare","Glare III","Holy","Holy III","Cure","Cure II","Medica","Medica II","Medica III",
            "Afflatus Solace","Afflatus Rapture","Afflatus Misery","Benediction","Tetragrammaton","Assize","Presence of Mind","Glare IV",
            "Aero","Aero II","Dia","Lucid Dreaming"], XaiverPvpPractice.BuildWHMPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildWHMPvP() => new(
        Job("Seraph Strike", "Glare IV", "Miracle of Nature", "Aquaveil", "Glare III",
            Focus.Stabilize, "承壓時先留意水流幕；後續攻擊不能取代保命。", delay: 1, safety: 81),
        new("治癒能量", "強化閃耀就緒", 60, 45, 18, Slot.Ogcd, Slot.Gcd, Slot.Ogcd));
}

#endregion
