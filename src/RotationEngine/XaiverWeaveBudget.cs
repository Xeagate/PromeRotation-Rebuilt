namespace PromeRotation.Rebuilt.Engine;

/// <summary>Limits off-GCD abilities per observed weaponskill/spell cycle without changing the client's animation lock.</summary>
public static class XaiverWeaveBudget
{
    public const int RetryMilliseconds = 110;
    public const float ShortCycleSeconds = 2.05f;
    public const float DefaultAbilityLockSeconds = 0.65f;
    private const float QueueMarginSeconds = 0.22f;

    public static bool CanWeave(int used, float gcdRemaining, bool shortGcd, float animationLock = 0,
        float actionLock = DefaultAbilityLockSeconds)
        => used >= 0 && used < (shortGcd ? 1 : 2) &&
           float.IsFinite(gcdRemaining) && gcdRemaining is > 0 and <= 10 &&
           float.IsFinite(animationLock) && animationLock is >= 0 and <= 0.01f &&
           float.IsFinite(actionLock) && actionLock is >= 0.45f and <= 2 &&
           gcdRemaining >= animationLock + actionLock + QueueMarginSeconds;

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
