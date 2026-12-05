namespace XaiverRotation.Engine;

public enum XaiverBardAction
{
    None, SingleFiller, AreaFiller, SingleProc, AreaProc, ApexArrow, BlastArrow,
    PitchPerfect, SingleCharge, AreaCharge, BattleVoice,
    PoisonBite, WindBite, IronJaws, WanderersMinuet, MagesBallad, ArmysPaeon,
    RagingStrikes, RadiantFinale, Barrage, ResonantArrow, RadiantEncore, EmpyrealArrow, Sidewinder
}

public enum XaiverDancerAction
{
    None, SingleCombo, AreaCombo, SingleProc, AreaProc, SaberDance, DanceOfTheDawn,
    StandardStep, TechnicalStep, NextDanceStep, DanceFinish,
    FanDance, FanDanceII, FanDanceIII, FanDanceIV,
    Tillana, StarfallDance, LastDance, FinishingMove, Devilment, Flourish
}

public sealed record XaiverBardMaintenance(
    double? OwnPoisonSeconds = null, double? OwnWindSeconds = null, bool TargetWillLiveForDots = false,
    double? SongRemainingSeconds = null, XaiverBardAction NextSong = XaiverBardAction.None,
    bool BattleVoiceExpected = false, bool BattleVoiceActive = false,
    bool MidcycleApexWindow = false, bool SharedChargeCappingSoon = false, bool HawksEyeActive = false,
    double? ResonantSeconds = null, double? EncoreSeconds = null, double? GcdSeconds = null);

public sealed record XaiverDancerTiming(
    bool DevilmentExpected = false, bool FlourishWouldOverwrite = false,
    IReadOnlyDictionary<XaiverDancerAction, double>? ProcSeconds = null, bool TechnicalStepApproaching = false,
    bool StandardFinishMissingBeforeBurst = false, bool DevilmentUnavailableAtLevel = false,
    bool ThreefoldFanDanceActive = false);

public sealed record XaiverRangedPlan<TAction>(TAction Gcd, TAction OffGcd) where TAction : struct, Enum;

/// <summary>Consumes synthetic, level-adjusted readiness and emits semantic recommendations.</summary>
public static class XaiverRangedRotation
{
    public static XaiverRangedPlan<XaiverBardAction> EvaluateBard(
        bool inCombat, bool hasTarget, bool areaMode, bool gcdReady, bool canWeave,
        bool burstWindow, int soulVoice, int repertoire, bool sharedChargesAtCap,
        IReadOnlySet<XaiverBardAction> ready, XaiverBardMaintenance? maintenance = null)
    {
        ArgumentNullException.ThrowIfNull(ready);
        ArgumentOutOfRangeException.ThrowIfNegative(soulVoice);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(soulVoice, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(repertoire);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(repertoire, 4);
        if (maintenance is not null)
        {
            ValidateDuration(maintenance.OwnPoisonSeconds);
            ValidateDuration(maintenance.OwnWindSeconds);
            ValidateDuration(maintenance.SongRemainingSeconds);
            ValidateDuration(maintenance.ResonantSeconds);
            ValidateDuration(maintenance.EncoreSeconds);
            ValidateDuration(maintenance.GcdSeconds);
            if (maintenance.NextSong is not (XaiverBardAction.None or XaiverBardAction.WanderersMinuet
                or XaiverBardAction.MagesBallad or XaiverBardAction.ArmysPaeon))
                throw new ArgumentOutOfRangeException(nameof(maintenance));
        }
        if (!inCombat || !hasTarget)
            return new(XaiverBardAction.None, XaiverBardAction.None);

        var gcd = XaiverBardAction.None;
        if (gcdReady)
        {
            if (ready.Contains(XaiverBardAction.BlastArrow))
                gcd = XaiverBardAction.BlastArrow;
            else if (ready.Contains(XaiverBardAction.ApexArrow) &&
                     (soulVoice == 100 || (soulVoice >= 80 &&
                         (burstWindow || maintenance?.MidcycleApexWindow == true))))
                gcd = XaiverBardAction.ApexArrow;
            else if (!areaMode && NeedsIronJawsBeforeFlexibleProcs(ready, maintenance))
                gcd = XaiverBardAction.IronJaws;
            else if (ready.Contains(XaiverBardAction.ResonantArrow))
                gcd = XaiverBardAction.ResonantArrow;
            else if (ready.Contains(XaiverBardAction.RadiantEncore))
                gcd = XaiverBardAction.RadiantEncore;
            else if (!areaMode && maintenance is { TargetWillLiveForDots: true, OwnPoisonSeconds: double poison, OwnWindSeconds: double wind })
                gcd = SelectDot(ready, poison, wind);

            if (gcd == XaiverBardAction.None)
                gcd = SelectMode(ready, areaMode, XaiverBardAction.AreaProc, XaiverBardAction.SingleProc,
                    XaiverBardAction.AreaFiller, XaiverBardAction.SingleFiller);
        }

        var offGcd = XaiverBardAction.None;
        if (canWeave)
        {
            var pitchReady = ready.Contains(XaiverBardAction.PitchPerfect);
            var waitingForVoice = maintenance is { BattleVoiceExpected: true, BattleVoiceActive: false };
            // Empyreal's fixed 15s recast must not drift behind flexible weaves,
            // including a song handoff, a party buff, or an already-capped charge.
            if (ready.Contains(XaiverBardAction.EmpyrealArrow))
                offGcd = XaiverBardAction.EmpyrealArrow;
            else if (pitchReady && repertoire is >= 1 and <= 3 &&
                (maintenance?.SongRemainingSeconds is > 0 and <= 3 ||
                    maintenance is { SongRemainingSeconds: > 0, NextSong: XaiverBardAction.MagesBallad }))
                offGcd = XaiverBardAction.PitchPerfect;
            else if (maintenance is { SongRemainingSeconds: not null, NextSong: not XaiverBardAction.None } &&
                     ready.Contains(maintenance.NextSong))
                offGcd = maintenance.NextSong;
            else if (ready.Contains(XaiverBardAction.BattleVoice))
                offGcd = XaiverBardAction.BattleVoice;
            else if (!waitingForVoice && ready.Contains(XaiverBardAction.RadiantFinale))
                offGcd = XaiverBardAction.RadiantFinale;
            else if (ready.Contains(XaiverBardAction.RagingStrikes))
                offGcd = XaiverBardAction.RagingStrikes;
            else if (pitchReady && repertoire == 3)
                offGcd = XaiverBardAction.PitchPerfect;
            else if (!waitingForVoice && maintenance?.HawksEyeActive != true && ready.Contains(XaiverBardAction.Barrage))
                offGcd = XaiverBardAction.Barrage;
            if (offGcd == XaiverBardAction.None)
            {
                var charge = SelectMode(ready, areaMode, XaiverBardAction.AreaCharge, XaiverBardAction.SingleCharge);
                if ((sharedChargesAtCap || maintenance?.SharedChargeCappingSoon == true) &&
                    charge != XaiverBardAction.None)
                    offGcd = charge;
                else if (ready.Contains(XaiverBardAction.Sidewinder))
                    offGcd = XaiverBardAction.Sidewinder;
                else if (burstWindow)
                    offGcd = charge;
            }
        }
        return new(gcd, offGcd);
    }

    public static XaiverRangedPlan<XaiverDancerAction> EvaluateDancer(
        bool inCombat, bool hasTarget, bool areaMode, bool gcdReady, bool canWeave,
        bool burstWindow, int esprit, int feathers, bool dancing,
        XaiverDancerAction danceProgress, IReadOnlySet<XaiverDancerAction> ready, bool? allowTechnicalStep = null,
        XaiverDancerTiming? timing = null)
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
            var mayUseTillana = timing?.DevilmentExpected != true;
            var mayStartTechnical = allowTechnicalStep ?? burstWindow;
            var refreshStandard = mayStartTechnical && timing is { StandardFinishMissingBeforeBurst: true } &&
                (ready.Contains(XaiverDancerAction.TechnicalStep) || timing.TechnicalStepApproaching);
            var expiring = ExpiringDancerProc(ready, timing?.ProcSeconds, esprit, areaMode, mayUseTillana);
            if (expiring != XaiverDancerAction.None)
                gcd = expiring;
            // In-combat recovery if a pre-pull Standard Finish wasn't done or fell off in downtime.
            // Don't hold Technical if neither path to the Standard buff is actually ready.
            else if (refreshStandard && ready.Contains(XaiverDancerAction.FinishingMove))
                gcd = XaiverDancerAction.FinishingMove;
            else if (refreshStandard && ready.Contains(XaiverDancerAction.StandardStep))
                gcd = XaiverDancerAction.StandardStep;
            else if (mayStartTechnical && ready.Contains(XaiverDancerAction.TechnicalStep))
                gcd = XaiverDancerAction.TechnicalStep;
            else if (esprit >= 50 && ready.Contains(XaiverDancerAction.DanceOfTheDawn))
                gcd = XaiverDancerAction.DanceOfTheDawn;
            else if (mayUseTillana && esprit <= 50 && ready.Contains(XaiverDancerAction.Tillana))
                gcd = XaiverDancerAction.Tillana;
            else if (mayUseTillana && esprit > 50 && ready.Contains(XaiverDancerAction.Tillana) && ready.Contains(XaiverDancerAction.SaberDance))
                gcd = XaiverDancerAction.SaberDance;
            else if (esprit >= (burstWindow ? 50 : 80) && ready.Contains(XaiverDancerAction.SaberDance))
                gcd = XaiverDancerAction.SaberDance;
            else if (ready.Contains(XaiverDancerAction.StarfallDance))
                gcd = XaiverDancerAction.StarfallDance;
            else if (ready.Contains(XaiverDancerAction.LastDance))
                gcd = XaiverDancerAction.LastDance;
            else if (ready.Contains(XaiverDancerAction.FinishingMove))
                gcd = XaiverDancerAction.FinishingMove;
            else if (timing?.TechnicalStepApproaching != true && ready.Contains(XaiverDancerAction.StandardStep))
                gcd = XaiverDancerAction.StandardStep;
            else
                gcd = SelectMode(ready, areaMode, XaiverDancerAction.AreaProc, XaiverDancerAction.SingleProc,
                    XaiverDancerAction.AreaCombo, XaiverDancerAction.SingleCombo);
        }

        var offGcd = XaiverDancerAction.None;
        if (canWeave && gcd is not (XaiverDancerAction.StandardStep or XaiverDancerAction.TechnicalStep))
        {
            if (ready.Contains(XaiverDancerAction.Devilment))
                offGcd = XaiverDancerAction.Devilment;
            else if (ready.Contains(XaiverDancerAction.FanDanceIII))
                offGcd = XaiverDancerAction.FanDanceIII;
            else if (ready.Contains(XaiverDancerAction.FanDanceIV))
                offGcd = XaiverDancerAction.FanDanceIV;
            else if (timing is not { FlourishWouldOverwrite: true } and not { TechnicalStepApproaching: true }
                          and not { DevilmentExpected: true } &&
                     ready.Contains(XaiverDancerAction.Flourish))
                offGcd = XaiverDancerAction.Flourish;
            else if (timing?.ThreefoldFanDanceActive != true &&
                (feathers == 4 || (feathers > 0 && (burstWindow && timing?.DevilmentExpected != true || timing?.DevilmentUnavailableAtLevel == true))))
                offGcd = SelectMode(ready, areaMode, XaiverDancerAction.FanDanceII, XaiverDancerAction.FanDance);
        }
        return new(gcd, offGcd);
    }

    private static XaiverDancerAction ExpiringDancerProc(IReadOnlySet<XaiverDancerAction> ready,
        IReadOnlyDictionary<XaiverDancerAction, double>? procSeconds, int esprit, bool area, bool mayUseTillana)
    {
        if (procSeconds is null) return XaiverDancerAction.None;
        var next = XaiverDancerAction.None;
        var shortest = 3d;
        Consider(XaiverDancerAction.DanceOfTheDawn, esprit >= 50);
        Consider(XaiverDancerAction.StarfallDance);
        Consider(XaiverDancerAction.LastDance);
        Consider(XaiverDancerAction.FinishingMove);
        Consider(XaiverDancerAction.Tillana, mayUseTillana && esprit <= 50);
        var proc = area && ready.Contains(XaiverDancerAction.AreaProc)
            ? XaiverDancerAction.AreaProc : XaiverDancerAction.SingleProc;
        Consider(proc, !area || proc == XaiverDancerAction.AreaProc || !ready.Contains(XaiverDancerAction.AreaCombo));
        return next;

        void Consider(XaiverDancerAction action, bool allowed = true)
        {
            if (allowed && ready.Contains(action) && procSeconds.TryGetValue(action, out var seconds) &&
                double.IsFinite(seconds) && seconds > 0 && seconds <= shortest &&
                (next == XaiverDancerAction.None || seconds < shortest))
            {
                shortest = seconds;
                next = action;
            }
        }
    }

    private static bool NeedsIronJawsBeforeFlexibleProcs(IReadOnlySet<XaiverBardAction> ready, XaiverBardMaintenance? state)
    {
        if (state is not { TargetWillLiveForDots: true, OwnPoisonSeconds: > 0,
                OwnWindSeconds: > 0, GcdSeconds: > 0 and <= 4 } ||
            !ready.Contains(XaiverBardAction.IronJaws))
            return false;
        var gcd = state.GcdSeconds.Value;
        var next = gcd + .2;
        var resonantReady = ready.Contains(XaiverBardAction.ResonantArrow);
        // A ready Resonant is selected before Encore. If both are ready, make sure
        // Encore can survive through BOTH the refresh and the ensuing Resonant GCD.
        var encoreDeadline = next + (resonantReady ? gcd : 0);
        return Math.Min(state.OwnPoisonSeconds.Value, state.OwnWindSeconds.Value) <= next &&
            (!resonantReady || state.ResonantSeconds > next) &&
            (!ready.Contains(XaiverBardAction.RadiantEncore) || state.EncoreSeconds > encoreDeadline);
    }

    private static XaiverBardAction SelectDot(IReadOnlySet<XaiverBardAction> ready, double poison, double wind)
    {
        const double refreshSeconds = 3;
        if (wind == 0 && ready.Contains(XaiverBardAction.WindBite))
            return XaiverBardAction.WindBite;
        if (poison == 0 && ready.Contains(XaiverBardAction.PoisonBite))
            return XaiverBardAction.PoisonBite;
        if (poison > 0 && wind > 0 && Math.Min(poison, wind) <= refreshSeconds &&
            ready.Contains(XaiverBardAction.IronJaws))
            return XaiverBardAction.IronJaws;
        if (wind <= refreshSeconds && ready.Contains(XaiverBardAction.WindBite))
            return XaiverBardAction.WindBite;
        if (poison <= refreshSeconds && ready.Contains(XaiverBardAction.PoisonBite))
            return XaiverBardAction.PoisonBite;
        return XaiverBardAction.None;
    }

    private static void ValidateDuration(double? seconds)
    {
        if (seconds is double value && (!double.IsFinite(value) || value is < 0 or > 45))
            throw new ArgumentOutOfRangeException(nameof(seconds));
    }

    private static TAction SelectMode<TAction>(IReadOnlySet<TAction> ready, bool areaMode,
        TAction areaPrimary, TAction singlePrimary, TAction areaFallback = default,
        TAction singleFallback = default) where TAction : struct, Enum
    {
        if (areaMode && ready.Contains(areaPrimary)) return areaPrimary;
        if (areaMode && ready.Contains(areaFallback)) return areaFallback;
        if (ready.Contains(singlePrimary)) return singlePrimary;
        return ready.Contains(singleFallback) ? singleFallback : default;
    }
}
