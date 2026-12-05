namespace XaiverRotation.Engine;

public readonly record struct XaiverOpenerRetryGrant(XaiverTimelinePlan Plan, XaiverTimelineContext Owner, bool AutomaticTargeting, bool AreaMode);

/// <summary>A native wipe can authorize one fresh arm of the very same, previously enabled plan.</summary>
public sealed class XaiverWipeOpenerRetry
{
    private XaiverOpenerRetryGrant? grant;
    private long confirmedAt;

    public bool IsPending => grant.HasValue;

    public void Queue(XaiverOpenerRetryGrant candidate, long now)
    {
        if (grant.HasValue || !candidate.Owner.IsValid || !candidate.Plan.ExecutesOpener) return;
        grant = candidate;
        confirmedAt = now;
    }

    public void Cancel() => grant = null;

    public XaiverOpenerRetryGrant? Consume(XaiverTimelinePlan? current, XaiverTimelineContext observed,
        long now, bool allowed, bool alive, bool inCombat, bool transitioning, bool hasCountdown)
    {
        if (grant is not { } retry) return null;
        if (!allowed || !ReferenceEquals(current, retry.Plan) ||
            (observed.IsValid && observed != retry.Owner) || now < confirmedAt || now - confirmedAt >= 45_000)
        {
            Cancel();
            return null;
        }

        // Death, the brief load/reset transition and an old visible countdown are not a new pull.
        if (now - confirmedAt < 1000 || !observed.IsValid || !alive || inCombat || transitioning || hasCountdown)
            return null;

        Cancel();
        return retry;
    }
}
