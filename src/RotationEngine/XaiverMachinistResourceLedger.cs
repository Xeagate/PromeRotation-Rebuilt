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

    private static bool IsValidState(XaiverMachinistResourceState state) =>
        double.IsFinite(state.Heat) && state.Heat is >= 0 and <= 100 &&
        double.IsFinite(state.Battery) && state.Battery is >= 0 and <= 100 &&
        state.Sequence >= 0;

    private static XaiverResourceUpdateResult Reject(
        XaiverResourceUpdateStatus status,
        XaiverMachinistResourceState current,
        string reason) => new(status, current, reason);
}
