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

    public static bool IsShortCycle(float cycleSeconds)
        => !float.IsFinite(cycleSeconds) || cycleSeconds < ShortCycleSeconds;
}
