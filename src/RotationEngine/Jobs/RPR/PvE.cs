namespace XaiverRotation.Engine;

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent ReaperGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        return FirstReady(ready, XaiverMeleeIntent.ShroudFollowUp);
    }

    private static XaiverMeleeIntent ReaperOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if ((state.SecondaryResource >= 50 || state.FreeEnshroud) && (state.BurstWindow || state.SecondaryResource == 100) && ready.Contains(XaiverMeleeIntent.Enshroud))
            return XaiverMeleeIntent.Enshroud;
        if (state.PrimaryResource >= 50)
            return Mode(state, XaiverMeleeIntent.BloodStalk, XaiverMeleeIntent.GrimSwathe);
        return XaiverMeleeIntent.None;
    }
}
