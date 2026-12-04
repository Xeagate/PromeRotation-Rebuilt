namespace PromeRotation.Rebuilt.Engine;

public static class XaiverBardChargePolicy
{
    public const float OvercapLeadSeconds = 8;

    public static bool ShouldSpendBeforeCap(int charges, int maximum, float? secondsUntilFull)
    {
        if (charges < 1 || maximum is < 1 or > 3 || charges > maximum) return false;
        return charges == maximum ||
            (charges == maximum - 1 && secondsUntilFull is float seconds && float.IsFinite(seconds) &&
                seconds is >= 0 and <= OvercapLeadSeconds);
    }
}
