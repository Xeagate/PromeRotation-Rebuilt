namespace PromeRotation.Rebuilt.Engine;

public enum XaiverBardAction
{
    None, SingleFiller, AreaFiller, SingleProc, AreaProc, ApexArrow, BlastArrow,
    PitchPerfect, SingleCharge, AreaCharge, BattleVoice
}

public enum XaiverDancerAction
{
    None, SingleCombo, AreaCombo, SingleProc, AreaProc, SaberDance, DanceOfTheDawn,
    StandardStep, TechnicalStep, NextDanceStep, DanceFinish,
    FanDance, FanDanceII, FanDanceIII, FanDanceIV
}

public sealed record XaiverRangedPlan<TAction>(TAction Gcd, TAction OffGcd) where TAction : struct, Enum;

/// <summary>Consumes synthetic, level-adjusted readiness and emits semantic recommendations.</summary>
public static class XaiverRangedRotation
{
    public static XaiverRangedPlan<XaiverBardAction> EvaluateBard(
        bool inCombat, bool hasTarget, bool areaMode, bool gcdReady, bool canWeave,
        bool burstWindow, int soulVoice, int repertoire, bool sharedChargesAtCap,
        IReadOnlySet<XaiverBardAction> ready)
    {
        ArgumentNullException.ThrowIfNull(ready);
        ArgumentOutOfRangeException.ThrowIfNegative(soulVoice);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(soulVoice, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(repertoire);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(repertoire, 3);
        if (!inCombat || !hasTarget)
            return new(XaiverBardAction.None, XaiverBardAction.None);

        var gcd = XaiverBardAction.None;
        if (gcdReady)
        {
            if (ready.Contains(XaiverBardAction.BlastArrow))
                gcd = XaiverBardAction.BlastArrow;
            else if (ready.Contains(XaiverBardAction.ApexArrow) &&
                     (soulVoice == 100 || (burstWindow && soulVoice >= 80)))
                gcd = XaiverBardAction.ApexArrow;
            else
                gcd = SelectMode(ready, areaMode, XaiverBardAction.AreaProc, XaiverBardAction.SingleProc,
                    XaiverBardAction.AreaFiller, XaiverBardAction.SingleFiller);
        }

        var offGcd = XaiverBardAction.None;
        if (canWeave)
        {
            if (repertoire == 3 && ready.Contains(XaiverBardAction.PitchPerfect))
                offGcd = XaiverBardAction.PitchPerfect;
            else if (burstWindow && ready.Contains(XaiverBardAction.BattleVoice))
                offGcd = XaiverBardAction.BattleVoice;
            else if (sharedChargesAtCap || burstWindow)
                offGcd = SelectMode(ready, areaMode, XaiverBardAction.AreaCharge, XaiverBardAction.SingleCharge);
        }
        return new(gcd, offGcd);
    }

    public static XaiverRangedPlan<XaiverDancerAction> EvaluateDancer(
        bool inCombat, bool hasTarget, bool areaMode, bool gcdReady, bool canWeave,
        bool burstWindow, int esprit, int feathers, bool dancing,
        XaiverDancerAction danceProgress, IReadOnlySet<XaiverDancerAction> ready)
    {
        ArgumentNullException.ThrowIfNull(ready);
        ArgumentOutOfRangeException.ThrowIfNegative(esprit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(esprit, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(feathers);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(feathers, 4);
        if (danceProgress is not (XaiverDancerAction.None or XaiverDancerAction.NextDanceStep or XaiverDancerAction.DanceFinish))
            throw new ArgumentOutOfRangeException(nameof(danceProgress));
        if (!inCombat || !hasTarget)
            return new(XaiverDancerAction.None, XaiverDancerAction.None);
        if (dancing)
        {
            var next = gcdReady && ready.Contains(danceProgress) ? danceProgress : XaiverDancerAction.None;
            return new(next, XaiverDancerAction.None);
        }

        var gcd = XaiverDancerAction.None;
        if (gcdReady)
        {
            if (burstWindow && ready.Contains(XaiverDancerAction.TechnicalStep))
                gcd = XaiverDancerAction.TechnicalStep;
            else if (esprit >= 50 && ready.Contains(XaiverDancerAction.DanceOfTheDawn))
                gcd = XaiverDancerAction.DanceOfTheDawn;
            else if (esprit >= (burstWindow ? 50 : 80) && ready.Contains(XaiverDancerAction.SaberDance))
                gcd = XaiverDancerAction.SaberDance;
            else if (ready.Contains(XaiverDancerAction.StandardStep))
                gcd = XaiverDancerAction.StandardStep;
            else
                gcd = SelectMode(ready, areaMode, XaiverDancerAction.AreaProc, XaiverDancerAction.SingleProc,
                    XaiverDancerAction.AreaCombo, XaiverDancerAction.SingleCombo);
        }

        var offGcd = XaiverDancerAction.None;
        if (canWeave && gcd is not (XaiverDancerAction.StandardStep or XaiverDancerAction.TechnicalStep))
        {
            if (ready.Contains(XaiverDancerAction.FanDanceIII))
                offGcd = XaiverDancerAction.FanDanceIII;
            else if (ready.Contains(XaiverDancerAction.FanDanceIV))
                offGcd = XaiverDancerAction.FanDanceIV;
            else if (feathers == 4 || (burstWindow && feathers > 0))
                offGcd = SelectMode(ready, areaMode, XaiverDancerAction.FanDanceII, XaiverDancerAction.FanDance);
        }
        return new(gcd, offGcd);
    }

    private static TAction SelectMode<TAction>(IReadOnlySet<TAction> ready, bool areaMode,
        TAction areaPrimary, TAction singlePrimary, TAction areaFallback = default,
        TAction singleFallback = default) where TAction : struct, Enum
    {
        if (areaMode && ready.Contains(areaPrimary)) return areaPrimary;
        if (ready.Contains(singlePrimary)) return singlePrimary;
        if (areaMode && ready.Contains(areaFallback)) return areaFallback;
        return ready.Contains(singleFallback) ? singleFallback : default;
    }
}
