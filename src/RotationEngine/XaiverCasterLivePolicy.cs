namespace PromeRotation.Rebuilt.Engine;

public static class XaiverCasterLivePolicy
{
    public static bool CanBeginCast(int adjustedMilliseconds, bool stationary) =>
        adjustedMilliseconds >= 0 && (adjustedMilliseconds == 0 || stationary);

    public static bool PreferBlackMana(int white, int black) =>
        white is >= 0 and <= 100 && black is >= 0 and <= 100 && black <= white;

    public static bool CanBeginRedMelee(int white, int black, float targetDistance, bool area = false) =>
        white is >= 50 and <= 100 && black is >= 50 and <= 100 &&
        float.IsFinite(targetDistance) && targetDistance <= (area ? 8 : 3);
}
