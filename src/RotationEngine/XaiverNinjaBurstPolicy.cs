namespace PromeRotation.Rebuilt.Engine;

/// <summary>Ninja burst admission and scheduling. Every chosen row still requires native readiness.</summary>
public static class XaiverNinjaBurstPolicy
{
    public const int PollMilliseconds = 30;
    public const int AfterInputMilliseconds = 90;
    public const int AfterNinjutsuMilliseconds = 90;

    // Both ordinary and TCJ ninjutsu have native GCD group 58, but their own
    // recasts are 1.5s and 1.0–1.5s, not Spinning Edge's nominal 2.5s.
    public static bool IsNinjutsuGcd(uint row) => row is 2265 or 2266 or 2267 or 2269 or 2270 or 2271 or
        16491 or 16492 or 18873 or 18875 or 18876 or 18877 or 18880 or 18881;

    public static bool CanUseKassatsu(bool canAlignStrike, bool shadowWalkerForTarget, float burstRemaining) =>
        !canAlignStrike || shadowWalkerForTarget || burstRemaining > 2.5f;

    public static bool CanSpendMudra(int charges, bool canAlignStrike, bool preparesStrike,
        bool kassatsu, float burstRemaining) =>
        kassatsu || charges > 0 && (preparesStrike || !canAlignStrike || burstRemaining > 1.5f || charges >= 2);

    public static bool KeepsSuitonPin(ulong pin, ulong currentTarget, float shadowSeconds, bool awaiting, bool expired) =>
        pin != 0 && !expired && (shadowSeconds > 0 || awaiting) && (currentTarget != 0);
}
