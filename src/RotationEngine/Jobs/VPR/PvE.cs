namespace XaiverRotation.Engine;

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent ViperGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.PrimaryResource >= 50 || state.FreeReawaken)
            return FirstReady(ready, XaiverMeleeIntent.ReawakenFollowUp, XaiverMeleeIntent.Reawaken);
        return FirstReady(ready, XaiverMeleeIntent.ReawakenFollowUp);
    }

    private static XaiverMeleeIntent ViperOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.BurstWindow && !state.FreeReawaken)
            return FirstReady(ready, XaiverMeleeIntent.SerpentsIre);
        return XaiverMeleeIntent.None;
    }
}
