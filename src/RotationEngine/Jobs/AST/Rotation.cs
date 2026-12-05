namespace XaiverRotation.Engine;

#region PvE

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

public static partial class XaiverRotationEngine
{
    private static JobRotation BuildASTRotation() => Job(
        33, "AST", XaiverPveAdapterKind.Healer, 33,
        ["Malefic","Malefic II","Malefic III","Malefic IV","Fall Malefic","Gravity","Gravity II","Benefic","Benefic II",
            "Helios","Aspected Helios","Helios Conjunction","Essential Dignity","Celestial Opposition","Celestial Intersection","Lightspeed","Divination","Oracle",
            "Combust","Combust II","Combust III","Lucid Dreaming"], XaiverPvpPractice.BuildASTPvP());
}

#endregion

#region PvP Offline

public sealed partial class XaiverPvpPractice
{
    internal static JobRules BuildASTPvP() => new(
        Job("Macrocosmos", "Microcosmos", "Gravity II", "Aspected Benefic", "Fall Malefic",
            Focus.Stabilize, "先保命，再依情境銜接大宇宙與小宇宙。", delay: 2, safety: 83),
        new("星力", "大宇宙持續中", 60, 50, 16, Slot.Gcd, Slot.Ogcd, Slot.Gcd));
}

#endregion
