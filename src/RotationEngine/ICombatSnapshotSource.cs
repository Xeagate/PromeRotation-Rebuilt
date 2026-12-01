namespace PromeRotation.Rebuilt.Engine;

/// <summary>
/// Read-only boundary between a host adapter and the independent Xaiver engine.
/// Implementations may copy host state into immutable DTOs; they must not issue
/// game actions, change targets, move the player, or mutate host state.
/// </summary>
public interface ICombatSnapshotSource
{
    XaiverSnapshotReadResult Read();
}

public enum XaiverSnapshotReadStatus
{
    Ready,
    Unavailable,
    Stale,
    Invalid
}

/// <summary>A transport result for a read-only snapshot source.</summary>
public sealed record XaiverSnapshotReadResult(
    XaiverSnapshotReadStatus Status,
    CombatSnapshot? Snapshot,
    string Message)
{
    public static XaiverSnapshotReadResult Available(CombatSnapshot snapshot) =>
        new(XaiverSnapshotReadStatus.Ready,
            snapshot ?? throw new ArgumentNullException(nameof(snapshot)), string.Empty);

    public static XaiverSnapshotReadResult Unavailable(string message) =>
        new(XaiverSnapshotReadStatus.Unavailable, null, message ?? string.Empty);
}

/// <summary>
/// Validates source output and freshness before it reaches a resolver.
/// This class never invokes an action or retains host-owned objects.
/// </summary>
public static class XaiverSnapshotSourceGuard
{
    private static readonly TimeSpan FutureClockTolerance = TimeSpan.FromSeconds(2);

    public static XaiverSnapshotReadResult Read(
        ICombatSnapshotSource source,
        DateTimeOffset now,
        TimeSpan maximumAge)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (maximumAge <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(maximumAge), "Maximum snapshot age must be positive.");

        XaiverSnapshotReadResult? result;
        try
        {
            result = source.Read();
        }
        catch (Exception)
        {
            // Host service failures must not escape into the resolver pipeline.
            // Do not expose the exception text or retain a partial host snapshot.
            return new(XaiverSnapshotReadStatus.Invalid, null,
                "Snapshot source failed to provide a valid observation.");
        }

        if (result is null)
            return new(XaiverSnapshotReadStatus.Invalid, null, "Snapshot source returned no result.");

        if (result.Status == XaiverSnapshotReadStatus.Unavailable)
        {
            return result.Snapshot is null
                ? result
                : new(XaiverSnapshotReadStatus.Invalid, null,
                    "Unavailable snapshot result must not contain a snapshot.");
        }

        if (result.Status != XaiverSnapshotReadStatus.Ready || result.Snapshot is null)
            return new(XaiverSnapshotReadStatus.Invalid, null,
                "Snapshot source returned an inconsistent status or missing snapshot.");

        var errors = XaiverSnapshotValidator.Validate(result.Snapshot);
        if (errors.Count > 0)
            return new(XaiverSnapshotReadStatus.Invalid, null,
                "Invalid combat snapshot: " + string.Join(" ", errors));

        if (result.Snapshot.CapturedAt > now + FutureClockTolerance)
            return new(XaiverSnapshotReadStatus.Invalid, null,
                "Snapshot timestamp is too far in the future.");

        if (now - result.Snapshot.CapturedAt > maximumAge)
            return new(XaiverSnapshotReadStatus.Stale, null,
                "Combat snapshot exceeded the configured maximum age.");

        return result;
    }
}
