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

    public static bool CanContinueRedAoe(int manaStacks, bool nativeComboMatches, float targetDistance) =>
        manaStacks is >= 0 and <= 2 && (manaStacks > 0 || nativeComboMatches) &&
        float.IsFinite(targetDistance) && targetDistance <= 8;

    public static bool CanEnterBlackAoeFire(int level, int mp, int hearts)
    {
        if (level is < 18 or > 100 || mp is < 0 or > 10000 || hearts is < 0 or > 3) return false;
        // No Heart generator below 58. Reserve extra MP for the shorter, non-Heart Fire/Flare sequence.
        if (level >= 58) return hearts > 0 && mp >= 2400;
        if (level >= 50) return mp >= 3800;
        return mp >= 3000;
    }

    // Caller has already observed zero charges. The group total spans all charges, not one.
    public static float? ReadNextMuseCharge(int maxCharges, float total, float elapsed)
    {
        if (maxCharges is < 1 or > 3 || !float.IsFinite(total) || !float.IsFinite(elapsed) ||
            total <= 0 || elapsed < 0) return null;
        var perCharge = total / maxCharges;
        if (perCharge is < 5 or > 180 || elapsed > perCharge) return null;
        return perCharge - elapsed;
    }

    public static bool ShouldDrawMotifForMuse(int castMilliseconds, float? secondsToCharge) =>
        castMilliseconds is >= 0 and <= 10000 && secondsToCharge is { } seconds &&
        float.IsFinite(seconds) && seconds >= 0 && seconds <= castMilliseconds / 1000f + 1;

    public static bool ShouldUseSummonerSearingLight(float? searingCooldown, long readyMilliseconds, bool damageDemi,
        float partyBuffSeconds) =>
        searingCooldown == 0 && readyMilliseconds >= 0 &&
        (damageDemi || float.IsFinite(partyBuffSeconds) && partyBuffSeconds > 0 || readyMilliseconds >= 6000);

    // Odd-minute stacks can carry forward if the next refill and Searing window still align.
    // Never hold on unknown timing or miss another Energy Drain for a distant burst.
    public static bool ShouldPoolSummonerAetherflow(float? refillCooldown, float? searingCooldown,
        long searingReadyMilliseconds, float partyBuffSeconds)
    {
        if (!float.IsFinite(partyBuffSeconds) || partyBuffSeconds > 0 ||
            refillCooldown is not float refill || !float.IsFinite(refill) || refill is < 0 or > 62 ||
            searingCooldown is not float searing || !float.IsFinite(searing) || searing is < 0 or > 61)
            return false;
        if (searing == 0)
            return searingReadyMilliseconds is >= 0 and < 6000;
        if (searing <= XaiverBurstWindow.PreparationSeconds)
            return true;
        return refill > 5 && searing <= refill + XaiverBurstWindow.PreparationSeconds;
    }

    public static bool PreferBlackRedFinisher(int white, int black, bool verfireReady, bool verstoneReady, bool inEmbolden)
    {
        if (white is < 0 or > 100 || black is < 0 or > 100) return false;
        // Outside burst, preserve the existing proc if doing so will not risk a 30-mana imbalance.
        if (inEmbolden || Math.Abs(white - black) >= 19 || verfireReady == verstoneReady)
            return black <= white;
        return verstoneReady;
    }

    public static bool CanCompleteSummonerCrimsonStrike(float targetDistance, bool strikeReady) =>
        strikeReady && float.IsFinite(targetDistance) && targetDistance <= 3;

    public static bool IsSummonerDemiGcd(string? resolvedAction) =>
        resolvedAction is "Astral Impulse" or "Astral Flare" or "Fountain of Fire" or "Brand of Purgatory"
            or "Umbral Impulse" or "Umbral Flare";
}
