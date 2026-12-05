namespace XaiverRotation.Engine;

public static partial class XaiverTankRotation
{
    private static XaiverTankIntent DarkKnightGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.Gauge >= 50 || state.FreeGaugeSpender)
            return SelectMode(state, ready, XaiverTankIntent.Bloodspiller, XaiverTankIntent.Quietus);
        return XaiverTankIntent.None;
    }

    private static XaiverTankIntent DarkKnightOffGcd(XaiverTankCombatState state, IReadOnlySet<XaiverTankIntent> ready)
    {
        if (state.SelfMitigationNeeded && state.Mp >= 3000 && ready.Contains(XaiverTankIntent.TheBlackestNight))
            return XaiverTankIntent.TheBlackestNight;
        if (state.HasTarget && (state.DarkArts || state.Mp - state.ReservedMp >= 3000))
            return SelectMode(state, ready, XaiverTankIntent.Edge, XaiverTankIntent.Flood);
        return XaiverTankIntent.None;
    }
}
