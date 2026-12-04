namespace PromeRotation.Rebuilt.Engine;

public enum XaiverMachinistSawForm { None, ChainSaw, Excavator }

public enum XaiverMachinistBurstDecision
{
    ContinueNormalWeave,
    HoldWeave,
    ApplyWildfire,
    ActivateHypercharge
}

/// <summary>Policy only: inputs describe one observed target and one legal weave window.</summary>
public static class XaiverMachinistLivePolicy
{
    public const float MinimumWeaveSeconds = 0.9f;
    private const float LatestBurstLeadSeconds = 1.4f;

    public static XaiverMachinistBurstDecision SelectBurstWeave(
        bool areaMode, int level, int heat, bool overheated, float gcdRemaining,
        bool wildfireReady, bool hyperchargeReady, bool wildfirePending, float ownWildfireRemaining,
        bool freeHypercharge = false, bool fullMetalBurstReady = false,
        bool preparingFullMetal = false, bool holdForObservedWindow = false)
    {
        if (!float.IsFinite(gcdRemaining) || gcdRemaining < MinimumWeaveSeconds ||
            !float.IsFinite(ownWildfireRemaining) || ownWildfireRemaining < 0 ||
            level is < 1 or > 100 || heat is < 0 or > 100)
            return XaiverMachinistBurstDecision.HoldWeave;

        if (areaMode || level < 45 || overheated)
            return XaiverMachinistBurstDecision.ContinueNormalWeave;
        if (preparingFullMetal || (heat < 50 && !freeHypercharge))
            return XaiverMachinistBurstDecision.ContinueNormalWeave;

        // Do not rely on a queued/submitted cast. The live adapter must observe our debuff.
        if (wildfirePending && ownWildfireRemaining == 0)
            return XaiverMachinistBurstDecision.HoldWeave;
        if (ownWildfireRemaining > 0)
            return hyperchargeReady && XaiverBurstWindow.DamageSlots(ownWildfireRemaining, gcdRemaining, 1.5f) >= 4
                ? XaiverMachinistBurstDecision.ActivateHypercharge
                : XaiverMachinistBurstDecision.ContinueNormalWeave;

        if (holdForObservedWindow)
            return XaiverMachinistBurstDecision.ContinueNormalWeave;

        if (wildfireReady && (hyperchargeReady || fullMetalBurstReady))
            return gcdRemaining <= LatestBurstLeadSeconds
                ? XaiverMachinistBurstDecision.ApplyWildfire
                : XaiverMachinistBurstDecision.HoldWeave;
        return XaiverMachinistBurstDecision.ContinueNormalWeave;
    }

    public static bool CanSpendHeat(int level, int heat, bool overheated, bool freeHypercharge) =>
        level >= 35 && !overheated && heat is >= 0 and <= 100 && (heat >= 50 || freeHypercharge);

    public static bool CanUseBarrel(int level, int heat, bool overheated, bool freeHypercharge, bool fullMetalReady) =>
        level >= 66 && heat is >= 0 and <= 50 && !overheated && !freeHypercharge && !fullMetalReady;

    public static bool CanUseFullMetal(int level, bool fullMetalReady, bool overheated) =>
        level >= 100 && fullMetalReady && !overheated;

    public static bool CanPrepareTool(int level, bool overheated, bool reassembled, bool pending, bool toolReady) =>
        level >= 10 && !overheated && !reassembled && !pending && toolReady;

    public static bool ShouldPrepareFullMetal(XaiverBurstForecast wildfire, int level, bool areaMode,
        bool barrelEnabled, bool fullMetalReady, bool overheated, bool freeHypercharge, float? barrelRecast) =>
        !areaMode && level >= 100 && barrelEnabled && !fullMetalReady && !overheated && !freeHypercharge &&
        wildfire.IsPreparing && barrelRecast is float recast && float.IsFinite(recast) &&
        recast is >= 0 and <= 4.5f &&
        wildfire.SecondsToWindow is float start && recast <= start + 2.5f;

    public static bool ShouldDeployRobot(XaiverBurstForecast wildfire, int battery, int expectedGain,
        bool areaMode, bool urgentWindow) =>
        battery is >= 50 and <= 100 && expectedGain is >= 0 and <= 20 &&
        (battery == 100 || battery + expectedGain > 100 ||
         (areaMode && battery >= 80) ||
         (!areaMode && (urgentWindow || wildfire.Phase == XaiverBurstPhase.Active) && battery >= 80) ||
         (!areaMode && !wildfire.IsPreparing && wildfire.Phase != XaiverBurstPhase.Active && battery >= 90));

    // Native readiness alone is sufficient. During partial recharge a verified live charge can
    // be paired with the client check that excludes only the recast, never the target/other conditions.
    public static bool CanUseDamageCharge(bool nativeReady, bool readyIgnoringRecast, int observedCharges) =>
        nativeReady || (observedCharges > 0 && readyIgnoringRecast);

    public static int RecoverChargeCount(int nativeCharges, int verifiedSharedCharges, int maximum,
        bool knownRecast, bool cooldownActive, float chargeInterval, float earnedSeconds)
    {
        if (maximum is < 1 or > 3) return 0;
        var positive = Math.Clamp(Math.Max(nativeCharges, verifiedSharedCharges), 0, maximum);
        if (!knownRecast) return positive;
        if (!cooldownActive) return maximum;
        if (!float.IsFinite(chargeInterval) || chargeInterval is < 5 or > 120 ||
            !float.IsFinite(earnedSeconds) || earnedSeconds < 0 || earnedSeconds > chargeInterval * maximum + 1)
            return positive;
        return Math.Max(positive, Math.Clamp((int)MathF.Floor(earnedSeconds / chargeInterval), 0, maximum));
    }

    public static bool CanWeaveOverheatDamage(int used, float remaining, float animationLock) =>
        used == 0 && float.IsFinite(remaining) && remaining is >= .76f and <= 1.75f &&
        float.IsFinite(animationLock) && animationLock is >= 0 and <= .01f;

    public static bool PreferSecondCharge(int firstCharges, int firstMaximum, int secondCharges, int secondMaximum,
        bool? lastWasFirst, bool areaMode)
    {
        bool full1 = firstMaximum > 0 && firstCharges >= firstMaximum;
        bool full2 = secondMaximum > 0 && secondCharges >= secondMaximum;
        if (full1 != full2) return full2;
        if (firstCharges != secondCharges) return secondCharges > firstCharges;
        return lastWasFirst ?? areaMode;
    }

    public static XaiverMachinistSawForm ResolveSawForm(int level, bool adjustedBase, bool adjustedFollowUp,
        float observedExcavatorSeconds, bool waitingForExcavator, bool followUpPending)
    {
        if (level < 90 || adjustedBase == adjustedFollowUp ||
            !float.IsFinite(observedExcavatorSeconds) || observedExcavatorSeconds is < 0 or > 31)
            return XaiverMachinistSawForm.None;

        if (adjustedFollowUp)
            return level >= 96 && observedExcavatorSeconds > 0 && !followUpPending
                ? XaiverMachinistSawForm.Excavator : XaiverMachinistSawForm.None;

        // Status and slot replacement can arrive on different frames. Do not treat the displayed base
        // action as a new Chain Saw while a proc is still live or during the bounded confirmation gap.
        return observedExcavatorSeconds == 0 && !waitingForExcavator
            ? XaiverMachinistSawForm.ChainSaw : XaiverMachinistSawForm.None;
    }

    public static bool IsExcavatorExpiring(float remaining, bool shortCycle) =>
        float.IsFinite(remaining) && remaining > 0 && remaining <= (shortCycle ? 1.75f : 3f);

    public static bool PreferAreaOverheat(bool areaMode, int level) => areaMode && level >= 52;
    public static bool PreferAreaFiller(bool areaMode, int level) => areaMode && level >= 18;
    public static bool CanApplyBioblaster(bool areaMode, int level, bool ownDotActive, bool pending) =>
        areaMode && level >= 72 && !ownDotActive && !pending;
}
