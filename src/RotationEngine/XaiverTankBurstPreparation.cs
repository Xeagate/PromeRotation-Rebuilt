namespace PromeRotation.Rebuilt.Engine;

public static class XaiverTankBurstPreparation
{
    public static bool MaySpendInfuriate(int gauge, int charges, int maxCharges,
        bool nascentChaos, bool innerRelease, bool berserk, bool surgingTempest)
        => gauge is >= 0 and <= 50 && charges > 0 && maxCharges > 0 && charges <= maxCharges &&
           !nascentChaos && (charges == maxCharges && !innerRelease ||
                            berserk || innerRelease && surgingTempest);

    public static bool ShouldCreateCartridgeSpace(int gauge, int capacity,
        bool noMercyActive, float noMercyCooldown, float bloodfestCooldown)
        => capacity is 2 or 3 && gauge >= capacity - 1 && gauge <= capacity &&
           !noMercyActive && Soon(noMercyCooldown) && Soon(bloodfestCooldown);

    private static bool Soon(float seconds) => float.IsFinite(seconds) && seconds is >= 0 and <= 5;
}
