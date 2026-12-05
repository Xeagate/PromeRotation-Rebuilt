namespace XaiverRotation.Engine;

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent GunbreakerGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Gauge >= 2 && state.BurstWindow && ready.Contains(XaiverTankIntent.DoubleDown))
            return XaiverTankIntent.DoubleDown;
        if (state.Gauge >= 1 && state.BurstWindow && ready.Contains(XaiverTankIntent.GnashingFang))
            return XaiverTankIntent.GnashingFang;
        if (state.Gauge >= 1 && (state.BurstWindow || (state.GunbreakerCartridgePressure ?? (state.Gauge == state.GaugeCapacity))))
            return SelectMode(state, ready, XaiverTankIntent.BurstStrike, XaiverTankIntent.FatedCircle);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent GunbreakerOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.HasTarget && ready.Contains(XaiverTankIntent.Continuation))
            return XaiverTankIntent.Continuation;
        if (state.HasTarget && state.BurstWindow && ready.Contains(XaiverTankIntent.NoMercy))
            return XaiverTankIntent.NoMercy;
        return XaiverTankIntent.None;
    }
}
