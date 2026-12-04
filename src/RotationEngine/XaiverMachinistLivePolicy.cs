namespace PromeRotation.Rebuilt.Engine;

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

    public static bool PreferAreaOverheat(bool areaMode, int level) => areaMode && level >= 52;
    public static bool PreferAreaFiller(bool areaMode, int level) => areaMode && level >= 18;
    public static bool CanApplyBioblaster(bool areaMode, int level, bool ownDotActive, bool pending) =>
        areaMode && level >= 72 && !ownDotActive && !pending;
}
