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
    private const float MinWildfireFollowUpSeconds = 7f;

    public static XaiverMachinistBurstDecision SelectBurstWeave(
        bool areaMode, int level, int heat, bool overheated, float gcdRemaining,
        bool wildfireReady, bool hyperchargeReady, bool wildfirePending, float ownWildfireRemaining)
    {
        if (!float.IsFinite(gcdRemaining) || gcdRemaining < MinimumWeaveSeconds ||
            !float.IsFinite(ownWildfireRemaining) || ownWildfireRemaining < 0 ||
            level is < 1 or > 100 || heat is < 0 or > 100)
            return XaiverMachinistBurstDecision.HoldWeave;

        if (areaMode || level < 45 || overheated || heat < 50)
            return XaiverMachinistBurstDecision.ContinueNormalWeave;

        // Do not rely on a queued/submitted cast. The live adapter must observe our debuff.
        if (wildfirePending && ownWildfireRemaining == 0)
            return XaiverMachinistBurstDecision.HoldWeave;
        if (ownWildfireRemaining > 0)
            return hyperchargeReady && ownWildfireRemaining >= MinWildfireFollowUpSeconds
                ? XaiverMachinistBurstDecision.ActivateHypercharge
                : XaiverMachinistBurstDecision.ContinueNormalWeave;

        if (wildfireReady && hyperchargeReady)
            return gcdRemaining <= LatestBurstLeadSeconds
                ? XaiverMachinistBurstDecision.ApplyWildfire
                : XaiverMachinistBurstDecision.HoldWeave;
        return XaiverMachinistBurstDecision.ContinueNormalWeave;
    }

    public static bool PreferAreaOverheat(bool areaMode, int level) => areaMode && level >= 52;
    public static bool PreferAreaFiller(bool areaMode, int level) => areaMode && level >= 18;
    public static bool CanApplyBioblaster(bool areaMode, int level, bool ownDotActive, bool pending) =>
        areaMode && level >= 72 && !ownDotActive && !pending;
}
