namespace XaiverRotation.Engine;

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent PaladinGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Mp >= 1000)
            return SelectMode(state, ready, XaiverTankIntent.HolySpirit, XaiverTankIntent.HolyCircle);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent PaladinOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.SelfMitigationNeeded && state.Gauge >= 50 && ready.Contains(XaiverTankIntent.Sheltron))
            return XaiverTankIntent.Sheltron;
        return XaiverTankIntent.None;
    }
}
