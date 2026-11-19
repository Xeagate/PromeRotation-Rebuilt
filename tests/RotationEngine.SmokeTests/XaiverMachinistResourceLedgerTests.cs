using PromeRotation.Rebuilt.Engine;

namespace PromeRotation.Rebuilt.SmokeTests;

internal static class XaiverMachinistResourceLedgerTests
{
    public static void Run()
    {
        var t0 = DateTimeOffset.UnixEpoch;
        var initial = new XaiverMachinistResourceState(40, 20, t0, 10);

        var applied = XaiverMachinistResourceLedger.ApplyEvent(initial,
            new XaiverMachinistResourceEvent(11, t0.AddSeconds(1), 10, 5, "verified synthetic event"));
        Assert(applied.Status == XaiverResourceUpdateStatus.Applied &&
               applied.State.Heat == 50 && applied.State.Battery == 25 &&
               applied.State.Sequence == 11,
            "Explicit resource event was not applied.");

        var duplicate = XaiverMachinistResourceLedger.ApplyEvent(applied.State,
            new XaiverMachinistResourceEvent(11, t0.AddSeconds(2), -5, 0, "duplicate"));
        Assert(duplicate.Status == XaiverResourceUpdateStatus.RejectedStaleSequence &&
               duplicate.State == applied.State,
            "Duplicate or stale event changed the resource ledger.");

        var outOfOrder = XaiverMachinistResourceLedger.ApplyEvent(applied.State,
            new XaiverMachinistResourceEvent(12, t0, 0, 0, "out-of-order"));
        Assert(outOfOrder.Status == XaiverResourceUpdateStatus.RejectedStaleTimestamp &&
               outOfOrder.State == applied.State,
            "Out-of-order event changed the resource ledger.");

        var overcap = XaiverMachinistResourceLedger.ApplyEvent(applied.State,
            new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), 60, 0, "overcap"));
        Assert(overcap.Status == XaiverResourceUpdateStatus.RejectedOutOfRange &&
               overcap.State == applied.State,
            "Out-of-range projected gauge was not rejected atomically.");

        var invalid = XaiverMachinistResourceLedger.ApplyEvent(applied.State,
            new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), double.NaN, 0, "invalid"));
        Assert(invalid.Status == XaiverResourceUpdateStatus.RejectedInvalidValue &&
               invalid.State == applied.State,
            "Non-finite resource delta was not rejected.");

        var authoritative = new XaiverMachinistResourceState(35, 70, t0.AddSeconds(3), 13);
        var reconciled = XaiverMachinistResourceLedger.Reconcile(applied.State, authoritative);
        Assert(reconciled.Status == XaiverResourceUpdateStatus.Reconciled &&
               reconciled.State == authoritative,
            "Newer authoritative resource snapshot did not reconcile the projection.");

        var staleSnapshot = XaiverMachinistResourceLedger.Reconcile(authoritative, applied.State);
        Assert(staleSnapshot.Status == XaiverResourceUpdateStatus.RejectedStaleSequence &&
               staleSnapshot.State == authoritative,
            "Stale authoritative snapshot overwrote the reconciled state.");

        var noPassiveRegen = XaiverMachinistResourceLedger.ApplyEvent(initial,
            new XaiverMachinistResourceEvent(11, t0.AddMinutes(5), 0, 0, "time-only"));
        Assert(noPassiveRegen.State.Heat == initial.Heat &&
               noPassiveRegen.State.Battery == initial.Battery,
            "Ledger invented passive resource regeneration without an explicit event.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
