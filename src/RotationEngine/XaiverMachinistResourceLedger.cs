namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Immutable, host-neutral MCH resource observation. Sequence is a caller-owned
/// monotonic revision, not a game packet or client event identifier.
/// </summary>
public sealed record XaiverMachinistResourceState(
    double Heat,
    double Battery,
    DateTimeOffset ObservedAt,
    long Sequence);

/// <summary>
/// Explicit resource delta supplied by an independently verified event source.
/// Deltas are never inferred from action names or guessed game mechanics.
/// </summary>
public sealed record XaiverMachinistResourceEvent(
    long Sequence,
    DateTimeOffset OccurredAt,
    double HeatDelta,
    double BatteryDelta,
    string Source);

public enum XaiverResourceUpdateStatus
{
    Applied,
    Reconciled,
    RejectedStaleSequence,
    RejectedStaleTimestamp,
    RejectedInvalidValue,
    RejectedOutOfRange
}

public sealed record XaiverResourceUpdateResult(
    XaiverResourceUpdateStatus Status,
    XaiverMachinistResourceState State,
    string Reason)
{
    public bool Accepted => Status is XaiverResourceUpdateStatus.Applied
        or XaiverResourceUpdateStatus.Reconciled;
}

/// <summary>
/// Deterministic reducer for MCH Heat/Battery observations. It deliberately
/// models only explicitly supplied deltas and authoritative snapshots; it
/// does not assume passive regeneration, action costs, or patch-specific rules.
/// </summary>
/// <summary>Atomic result of projecting explicit, scheduled resource events.</summary>
public sealed record XaiverMachinistProjectionResult(
    bool Success,
    XaiverMachinistResourceState State,
    int AppliedEventCount,
    XaiverResourceUpdateStatus? RejectionStatus,
    string Reason);

public static class XaiverMachinistResourceLedger
{
    public static XaiverResourceUpdateResult ApplyEvent(
        XaiverMachinistResourceState current,
        XaiverMachinistResourceEvent resourceEvent)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(resourceEvent);

        if (!IsValidState(current) ||
            resourceEvent.Sequence < 0 ||
            !double.IsFinite(resourceEvent.HeatDelta) ||
            !double.IsFinite(resourceEvent.BatteryDelta) ||
            string.IsNullOrWhiteSpace(resourceEvent.Source))
            return Reject(XaiverResourceUpdateStatus.RejectedInvalidValue, current,
                "State or event metadata contains an invalid value.");

        if (resourceEvent.Sequence <= current.Sequence)
            return Reject(XaiverResourceUpdateStatus.RejectedStaleSequence, current,
                "Event sequence must be newer than the current state.");

        if (resourceEvent.OccurredAt < current.ObservedAt)
            return Reject(XaiverResourceUpdateStatus.RejectedStaleTimestamp, current,
                "Event timestamp cannot precede the current observation.");

        var heat = current.Heat + resourceEvent.HeatDelta;
        var battery = current.Battery + resourceEvent.BatteryDelta;
        if (!double.IsFinite(heat) || !double.IsFinite(battery))
            return Reject(XaiverResourceUpdateStatus.RejectedInvalidValue, current,
                "Projected gauge value is not finite.");

        if (heat is < 0 or > 100 || battery is < 0 or > 100)
            return Reject(XaiverResourceUpdateStatus.RejectedOutOfRange, current,
                "Event would move Heat or Battery outside the supported 0-100 range.");

        var next = new XaiverMachinistResourceState(
            heat, battery, resourceEvent.OccurredAt, resourceEvent.Sequence);
        return new(XaiverResourceUpdateStatus.Applied, next,
            $"Applied explicit resource delta from {resourceEvent.Source}.");
    }

    /// <summary>Replaces the projection with a newer authoritative observation.</summary>
    public static XaiverResourceUpdateResult Reconcile(
        XaiverMachinistResourceState current,
        XaiverMachinistResourceState authoritative)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(authoritative);

        if (!IsValidState(current) || !IsValidState(authoritative))
            return Reject(XaiverResourceUpdateStatus.RejectedInvalidValue, current,
                "Current or authoritative state contains an invalid gauge or sequence.");

        if (authoritative.Sequence <= current.Sequence)
            return Reject(XaiverResourceUpdateStatus.RejectedStaleSequence, current,
                "Authoritative sequence must be newer than the current state.");

        if (authoritative.ObservedAt < current.ObservedAt)
            return Reject(XaiverResourceUpdateStatus.RejectedStaleTimestamp, current,
                "Authoritative timestamp cannot precede the current observation.");

        return new(XaiverResourceUpdateStatus.Reconciled, authoritative,
            "Projection replaced by a newer authoritative observation.");
    }


    /// <summary>
    /// Projects only the supplied events through a horizon. Events must be
    /// supplied in sequence order; the operation is atomic and returns the
    /// original state if any included event is invalid or out of order.
    /// Events after the horizon are ignored. No passive regeneration or
    /// unprovided action effects are synthesized.
    /// </summary>
    public static XaiverMachinistProjectionResult Project(
        XaiverMachinistResourceState current,
        IReadOnlyList<XaiverMachinistResourceEvent> events,
        DateTimeOffset through)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(events);

        if (!IsValidState(current))
            return new(false, current, 0,
                XaiverResourceUpdateStatus.RejectedInvalidValue,
                "Starting resource state is invalid.");

        if (through < current.ObservedAt)
            return new(false, current, 0,
                XaiverResourceUpdateStatus.RejectedStaleTimestamp,
                "Projection horizon cannot precede the starting observation.");

        long previousSequence = current.Sequence;
        var previousTimestamp = current.ObservedAt;
        foreach (var item in events)
        {
            if (item is null)
                return new(false, current, 0,
                    XaiverResourceUpdateStatus.RejectedInvalidValue,
                    "Projection contains a null event.");
            if (item.Sequence <= previousSequence)
                return new(false, current, 0,
                    XaiverResourceUpdateStatus.RejectedStaleSequence,
                    "Projection events must be strictly increasing by sequence.");
            if (item.OccurredAt < previousTimestamp)
                return new(false, current, 0,
                    XaiverResourceUpdateStatus.RejectedStaleTimestamp,
                    "Projection events must be ordered by non-decreasing timestamp.");
            previousSequence = item.Sequence;
            previousTimestamp = item.OccurredAt;
        }

        var projected = current;
        var applied = 0;
        foreach (var item in events)
        {
            if (item.OccurredAt > through)
                continue;

            var update = ApplyEvent(projected, item);
            if (!update.Accepted)
                return new(false, current, 0, update.Status,
                    $"Projection rejected atomically: {update.Reason}");

            projected = update.State;
            applied++;
        }

        return new(true, projected, applied, null,
            $"Projected {applied} explicit resource event(s) through {through:O}.");
    }

    private static bool IsValidState(XaiverMachinistResourceState state) =>
        double.IsFinite(state.Heat) && state.Heat is >= 0 and <= 100 &&
        double.IsFinite(state.Battery) && state.Battery is >= 0 and <= 100 &&
        state.Sequence >= 0;

    private static XaiverResourceUpdateResult Reject(
        XaiverResourceUpdateStatus status,
        XaiverMachinistResourceState current,
        string reason) => new(status, current, reason);
}
