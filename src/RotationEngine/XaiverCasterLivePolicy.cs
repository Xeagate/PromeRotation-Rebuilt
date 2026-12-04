namespace PromeRotation.Rebuilt.Engine;

public static class XaiverCasterLivePolicy
{
    public static bool CanBeginCast(int adjustedMilliseconds, bool stationary) =>
        adjustedMilliseconds >= 0 && (adjustedMilliseconds == 0 || stationary);

    public static bool PreferBlackMana(int white, int black) =>
        white is >= 0 and <= 100 && black is >= 0 and <= 100 && black <= white;

    public static bool CanBeginRedMelee(int white, int black, float targetDistance, bool area = false, bool swordplay = false) =>
        white is >= 0 and <= 100 && black is >= 0 and <= 100 && (swordplay || white >= 50 && black >= 50) &&
        float.IsFinite(targetDistance) && targetDistance <= (area ? 8 : swordplay ? 25 : 3);

    public static bool CanSpendSubtractivePalette(int gauge, bool spectrum, bool paletteActive, bool monochromeActive) =>
        gauge is >= 0 and <= 100 && (gauge >= 50 || spectrum) && !paletteActive && !monochromeActive;
}
