namespace XaiverRotation.Engine;

/// <summary>Counts only from a combat-to-idle edge in the same armed session.</summary>
public sealed class XaiverPostCombatStop
{
    public const int DefaultDelaySeconds = 8;
    public const int MinDelaySeconds = 1;
    public const int MaxDelaySeconds = 60;
    private bool sawCombat;
    private long? idleSince;
    private long? lastObserved;
    public int? RemainingSeconds { get; private set; }

    public bool Observe(bool enabled, bool inCombat, long now, int delaySeconds)
    {
        if (!enabled || now < 0 || (lastObserved is long prior && now < prior))
        {
            Reset();
            return false;
        }

        lastObserved = now;
        if (inCombat)
        {
            sawCombat = true;
            idleSince = null;
            RemainingSeconds = null;
            return false;
        }
        if (!sawCombat) return false;

        idleSince ??= now;
        var remaining = DelaySeconds(delaySeconds) * 1000L - (now - idleSince.Value);
        RemainingSeconds = (int)Math.Max(0, (remaining + 999) / 1000);
        return remaining <= 0;
    }

    public static int DelaySeconds(int seconds) => Math.Clamp(seconds, MinDelaySeconds, MaxDelaySeconds);

    public void Reset()
    {
        sawCombat = false;
        idleSince = lastObserved = null;
        RemainingSeconds = null;
    }
}
