namespace XaiverRotation.Engine;

public enum XaiverWeaveCheck
{
    Allowed,
    InvalidTiming,
    ShortCycleLimit,
    CycleLimit,
    AnimationLock,
    WouldClipGcd
}

/// <summary>Limits off-GCD abilities per observed weaponskill/spell cycle without changing the client's animation lock.</summary>
public static class XaiverWeaveBudget
{
    public const int RetryMilliseconds = 110;
    public const float ShortCycleSeconds = 2.05f;
    public const float DefaultAbilityLockSeconds = 0.65f;
    private const float QueueMarginSeconds = 0.22f;

    public static bool CanWeave(int used, float gcdRemaining, bool shortGcd, float animationLock = 0,
        float actionLock = DefaultAbilityLockSeconds)
        => Check(used, gcdRemaining, shortGcd, animationLock, actionLock) == XaiverWeaveCheck.Allowed;

    public static bool CanWeave(int used, float gcdRemaining, bool shortGcd, float animationLock,
        out XaiverWeaveCheck result, float actionLock = DefaultAbilityLockSeconds)
    {
        result = Check(used, gcdRemaining, shortGcd, animationLock, actionLock);
        return result == XaiverWeaveCheck.Allowed;
    }

    public static XaiverWeaveCheck Check(int used, float gcdRemaining, bool shortGcd, float animationLock = 0,
        float actionLock = DefaultAbilityLockSeconds)
    {
        if (!float.IsFinite(actionLock) || actionLock is < 0.45f or > 2)
            return XaiverWeaveCheck.InvalidTiming;
        return CheckWindow(used, gcdRemaining, shortGcd, animationLock, 10,
            animationLock + actionLock + QueueMarginSeconds);
    }

    internal static XaiverWeaveCheck CheckWindow(int used, float remaining, bool shortGcd,
        float animationLock, float maximum, float minimum)
    {
        if (used < 0 || !float.IsFinite(remaining) || remaining <= 0 || remaining > maximum ||
            !float.IsFinite(animationLock) || animationLock < 0)
            return XaiverWeaveCheck.InvalidTiming;
        if (used >= (shortGcd ? 1 : 2))
            return shortGcd ? XaiverWeaveCheck.ShortCycleLimit : XaiverWeaveCheck.CycleLimit;
        if (animationLock > 0.01f)
            return XaiverWeaveCheck.AnimationLock;
        return remaining >= minimum ? XaiverWeaveCheck.Allowed : XaiverWeaveCheck.WouldClipGcd;
    }

    public static bool CanFitTwo(float gcdRemaining, float firstActionLock = DefaultAbilityLockSeconds,
        float secondActionLock = DefaultAbilityLockSeconds)
        => CanWeave(0, gcdRemaining, false, 0, firstActionLock) &&
           CanWeave(1, gcdRemaining - firstActionLock - RetryMilliseconds / 1000f, false, 0, secondActionLock);

    // A queued/manual weaponskill may become visible only after animation lock has cleared.
    // Detect the clock restart without requiring an observation in the first 250ms of the new GCD.
    public static bool ObservedNewCycle(float previousElapsed, float elapsed) =>
        float.IsFinite(previousElapsed) && float.IsFinite(elapsed) &&
        elapsed >= 0 && previousElapsed - elapsed > .25f;

    public static bool IsShortCycle(float cycleSeconds)
        => !float.IsFinite(cycleSeconds) || cycleSeconds < ShortCycleSeconds;
}
