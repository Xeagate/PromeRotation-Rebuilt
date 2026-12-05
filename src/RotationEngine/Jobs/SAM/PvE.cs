namespace XaiverRotation.Engine;

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent SamuraiGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        return FirstReady(ready, XaiverMeleeIntent.TsubameGaeshi, XaiverMeleeIntent.Iaijutsu);
    }

    private static XaiverMeleeIntent SamuraiOffGcd(XaiverMeleeState state)
    {
        if (state.PrimaryResource >= (state.BurstWindow ? 25 : 85))
            return Mode(state, XaiverMeleeIntent.Shinten, XaiverMeleeIntent.Kyuten);
        return XaiverMeleeIntent.None;
    }
}
