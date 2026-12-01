using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverSnapshotSourceContractTests
{
    public static void Run()
    {
        var now = DateTimeOffset.UnixEpoch.AddMinutes(10);
        var fresh = new CombatSnapshot(
            now.AddSeconds(-1), "PLD", true, 0,
            new Dictionary<uint, ActionSnapshot>
            {
                [7] = new(7, true, true, 0, 1, 1, false)
            },
            new HashSet<uint>(), new HashSet<uint>());

        var ready = XaiverSnapshotSourceGuard.Read(
            new FixedSource(XaiverSnapshotReadResult.Available(fresh)), now, TimeSpan.FromSeconds(3));
        if (ready.Status != XaiverSnapshotReadStatus.Ready || ready.Snapshot != fresh)
            throw new Exception("A fresh valid read-only snapshot was not accepted.");

        var stale = XaiverSnapshotSourceGuard.Read(
            new FixedSource(XaiverSnapshotReadResult.Available(fresh with
            {
                CapturedAt = now.AddSeconds(-4)
            })), now, TimeSpan.FromSeconds(3));
        if (stale.Status != XaiverSnapshotReadStatus.Stale || stale.Snapshot is not null)
            throw new Exception("A stale snapshot was not rejected before resolver use.");

        var future = XaiverSnapshotSourceGuard.Read(
            new FixedSource(XaiverSnapshotReadResult.Available(fresh with
            {
                CapturedAt = now.AddSeconds(3)
            })), now, TimeSpan.FromSeconds(3));
        if (future.Status != XaiverSnapshotReadStatus.Invalid || future.Snapshot is not null)
            throw new Exception("A snapshot with a future timestamp was not rejected.");

        var malformed = XaiverSnapshotSourceGuard.Read(
            new FixedSource(XaiverSnapshotReadResult.Available(fresh with
            {
                GlobalCooldownRemainingSeconds = double.NaN
            })), now, TimeSpan.FromSeconds(3));
        if (malformed.Status != XaiverSnapshotReadStatus.Invalid || malformed.Snapshot is not null)
            throw new Exception("A malformed snapshot crossed the read-only source boundary.");

        var unavailable = XaiverSnapshotSourceGuard.Read(
            new FixedSource(XaiverSnapshotReadResult.Unavailable("Host state is not available.")),
            now, TimeSpan.FromSeconds(3));
        if (unavailable.Status != XaiverSnapshotReadStatus.Unavailable || unavailable.Snapshot is not null)
            throw new Exception("An unavailable host snapshot was not represented explicitly.");

        var inconsistent = XaiverSnapshotSourceGuard.Read(
            new FixedSource(new XaiverSnapshotReadResult(
                XaiverSnapshotReadStatus.Unavailable, fresh, "inconsistent")),
            now, TimeSpan.FromSeconds(3));
        if (inconsistent.Status != XaiverSnapshotReadStatus.Invalid)
            throw new Exception("An inconsistent unavailable result containing a snapshot was accepted.");

        var throwing = XaiverSnapshotSourceGuard.Read(
            new ThrowingSource(), now, TimeSpan.FromSeconds(3));
        if (throwing.Status != XaiverSnapshotReadStatus.Invalid ||
            throwing.Snapshot is not null ||
            throwing.Message.Contains("sensitive host detail", StringComparison.Ordinal))
            throw new Exception("A failed host read escaped or exposed host exception detail.");

        try
        {
            XaiverSnapshotSourceGuard.Read(new FixedSource(
                XaiverSnapshotReadResult.Available(fresh)), now, TimeSpan.Zero);
            throw new Exception("A zero maximum snapshot age was accepted.");
        }
        catch (ArgumentOutOfRangeException) { }
    }

    private sealed class ThrowingSource : ICombatSnapshotSource
    {
        public XaiverSnapshotReadResult Read() =>
            throw new InvalidOperationException("sensitive host detail");
    }

    private sealed class FixedSource(XaiverSnapshotReadResult result) : ICombatSnapshotSource
    {
        public XaiverSnapshotReadResult Read() => result;
    }
}
