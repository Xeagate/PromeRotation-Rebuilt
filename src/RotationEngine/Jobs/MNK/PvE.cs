namespace XaiverRotation.Engine;

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent MonkGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        return FirstReady(ready, XaiverMeleeIntent.MasterfulBlitz);
    }

    private static XaiverMeleeIntent MonkOffGcd(XaiverMeleeState state)
    {
        return SelectMonkOffGcd(state);
    }

    private static XaiverMeleeIntent SelectMonkOffGcd(XaiverMeleeState state)
    {
        var chakra = state.PrimaryResource >= 5
            ? Mode(state, XaiverMeleeIntent.SingleChakra, XaiverMeleeIntent.AreaChakra) : XaiverMeleeIntent.None;
        return chakra == XaiverMeleeIntent.None && state.BurstWindow
            ? FirstReady(state.Ready, XaiverMeleeIntent.Brotherhood) : chakra;
    }
}
