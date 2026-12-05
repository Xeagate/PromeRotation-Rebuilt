namespace XaiverRotation.Engine;

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent NinjaGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        return FirstReady(ready, XaiverMeleeIntent.Ninjutsu);
    }

    private static XaiverMeleeIntent NinjaOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.PrimaryResource >= 50 && state.BurstWindow && ready.Contains(XaiverMeleeIntent.Bunshin))
            return XaiverMeleeIntent.Bunshin;
        if (state.PrimaryResource >= (state.BurstWindow ? 50 : 90))
            return Mode(state, XaiverMeleeIntent.SingleNinki, XaiverMeleeIntent.AreaNinki);
        return XaiverMeleeIntent.None;
    }
}
