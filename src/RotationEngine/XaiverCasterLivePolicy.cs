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
    // Keep resource decisions bounded by the currently observed action and buff states.
    public static bool ShouldPrepareManafication(bool emboldenReady, bool inEmbolden, bool comboInProgress,
        bool swordplayActive, bool prefulgencePending, bool paidComboReady, bool swordplayInRange) =>
        !comboInProgress && !swordplayActive && !prefulgencePending && swordplayInRange &&
        (inEmbolden || emboldenReady && !paidComboReady);

    public static bool ShouldHoldRedEmbolden(long readyMilliseconds, bool comboInProgress, bool paidComboReady, bool swordplayReady) =>
        readyMilliseconds is >= 0 and < 6000 && !comboInProgress && !paidComboReady && !swordplayReady;

    public static bool ShouldSpendPrefulgence(float seconds, bool inEmbolden) =>
        float.IsFinite(seconds) && seconds > 0 && (inEmbolden || seconds <= 6);

    public static bool CanDrawPictoMotif(bool stationary, bool starryMuse, bool hyperphantasia) =>
        stationary && !starryMuse && !hyperphantasia;

    public static bool ShouldHoldSummonForSlipstream(float favorSeconds, long heldMilliseconds) =>
        float.IsFinite(favorSeconds) && favorSeconds > 3.5f && heldMilliseconds is >= 0 and < 2500;

    public static bool CanRecoverCarbuncle(long absentMilliseconds, long sinceAcceptedSummonMilliseconds) =>
        absentMilliseconds >= 1000 && sinceAcceptedSummonMilliseconds >= 6000;

    public static bool CanBridgeBlackFlareStar(int mp, int hearts, int soul)
    {
        if (mp is < 800 or > 10000 || hearts is < 0 or > 3 || soul is < 3 or > 5)
            return false;
        var casts = 6 - soul;
        var discounted = Math.Min(hearts, casts);
        return mp < discounted * 800 + (casts - discounted) * 1600;
    }
}
