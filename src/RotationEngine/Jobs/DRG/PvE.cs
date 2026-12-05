namespace XaiverRotation.Engine;

public static partial class XaiverMeleeRotation
{
    private static XaiverMeleeIntent DragoonOffGcd(XaiverMeleeState state)
    {
        var ready = state.Ready;
        if (state.LifeOfTheDragon)
            return FirstReady(ready, XaiverMeleeIntent.Stardiver, XaiverMeleeIntent.Nastrond);
        if (state.BurstWindow)
            return FirstReady(ready, XaiverMeleeIntent.BattleLitany, XaiverMeleeIntent.Geirskogul);
        return XaiverMeleeIntent.None;
    }
}
