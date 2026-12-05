namespace XaiverRotation.Engine;

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent WarriorGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Gauge >= 50 || state.FreeGaugeSpender)
            return SelectMode(state, ready, XaiverTankIntent.BeastSingleSpender, XaiverTankIntent.BeastAreaSpender);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent WarriorOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.HasTarget && state.BurstWindow && ready.Contains(XaiverTankIntent.InnerRelease))
            return XaiverTankIntent.InnerRelease;
        if (state.HasTarget && state.InfuriateAtCap && state.GaugeCapacity - state.Gauge >= 50 && !state.FreeGaugeSpender && ready.Contains(XaiverTankIntent.Infuriate))
            return XaiverTankIntent.Infuriate;
        return XaiverTankIntent.None;
    }
}
