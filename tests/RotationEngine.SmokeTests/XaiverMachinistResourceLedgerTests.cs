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

        var capped = XaiverMachinistResourceLedger.ApplyEvent(initial,
            new XaiverMachinistResourceEvent(11, t0.AddSeconds(1), 60, 80, "exact-cap"));
        Assert(capped.Accepted && capped.State.Heat == 100 && capped.State.Battery == 100,
            "Exact gauge cap must be accepted.");
        foreach (var delta in new[] { (1d, 0d), (0d, 1d), (1d, 1d), (-101d, 0d), (0d, -101d) })
        {
            var rejected = XaiverMachinistResourceLedger.ApplyEvent(capped.State,
                new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), delta.Item1, delta.Item2, "boundary"));
            Assert(rejected.Status == XaiverResourceUpdateStatus.RejectedOutOfRange &&
                   rejected.State == capped.State, "Gauge boundary must reject atomically.");
        }
        var depleted = XaiverMachinistResourceLedger.ApplyEvent(capped.State,
            new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), -100, -100, "exact-zero"));
        Assert(depleted.Accepted && depleted.State.Heat == 0 && depleted.State.Battery == 0,
            "Exact zero must be accepted.");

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


        var projected = XaiverMachinistResourceLedger.Project(initial,
            new[]
            {
                new XaiverMachinistResourceEvent(11, t0.AddSeconds(1), 10, 5, "scheduled-one"),
                new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), -5, 10, "scheduled-two"),
                new XaiverMachinistResourceEvent(13, t0.AddSeconds(10), 50, 50, "beyond-horizon")
            }, t0.AddSeconds(3));
        Assert(projected.Success && projected.AppliedEventCount == 2 &&
               projected.State.Heat == 45 && projected.State.Battery == 35 &&
               projected.State.Sequence == 12,
            "Projection did not apply only explicit events inside the horizon.");

        var sameTimestampEvents = XaiverMachinistResourceLedger.Project(initial,
            new[]
            {
                new XaiverMachinistResourceEvent(11, t0.AddSeconds(1), 5, 0, "same-time-one"),
                new XaiverMachinistResourceEvent(12, t0.AddSeconds(1), 0, 5, "same-time-two")
            }, t0.AddSeconds(1));
        Assert(sameTimestampEvents.Success && sameTimestampEvents.AppliedEventCount == 2 &&
               sameTimestampEvents.State.Heat == 45 && sameTimestampEvents.State.Battery == 25,
            "Projection rejected distinct ordered events sharing the same timestamp.");

        var ignoredFuturePayload = XaiverMachinistResourceLedger.Project(initial,
            new[]
            {
                new XaiverMachinistResourceEvent(11, t0.AddSeconds(10), double.NaN, 0, "")
            }, t0.AddSeconds(3));
        Assert(ignoredFuturePayload.Success && ignoredFuturePayload.AppliedEventCount == 0 &&
               ignoredFuturePayload.State == initial,
            "Projection did not ignore an event payload strictly beyond its horizon.");

        var atomicFailure = XaiverMachinistResourceLedger.Project(initial,
            new[]
            {
                new XaiverMachinistResourceEvent(11, t0.AddSeconds(1), 10, 0, "valid"),
                new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), 100, 0, "invalid-overcap")
            }, t0.AddSeconds(3));
        Assert(!atomicFailure.Success && atomicFailure.AppliedEventCount == 0 &&
               atomicFailure.State == initial &&
               atomicFailure.RejectionStatus == XaiverResourceUpdateStatus.RejectedOutOfRange,
            "Failed projection was not rolled back atomically.");

        var unorderedProjection = XaiverMachinistResourceLedger.Project(initial,
            new[]
            {
                new XaiverMachinistResourceEvent(12, t0.AddSeconds(2), 0, 0, "later-sequence"),
                new XaiverMachinistResourceEvent(11, t0.AddSeconds(3), 0, 0, "older-sequence")
            }, t0.AddSeconds(4));
        Assert(!unorderedProjection.Success &&
               unorderedProjection.State == initial &&
               unorderedProjection.RejectionStatus == XaiverResourceUpdateStatus.RejectedStaleSequence,
            "Projection accepted events in non-monotonic sequence order.");

        var futureOutOfOrder = XaiverMachinistResourceLedger.Project(initial,
            new[]
            {
                new XaiverMachinistResourceEvent(12, t0.AddSeconds(10), 0, 0, "future-first"),
                new XaiverMachinistResourceEvent(11, t0.AddSeconds(2), 0, 0, "past-second")
            }, t0.AddSeconds(3));
        Assert(!futureOutOfOrder.Success &&
               futureOutOfOrder.RejectionStatus == XaiverResourceUpdateStatus.RejectedStaleSequence,
            "Projection ignored invalid sequence ordering because the first event was beyond the horizon.");

        var pastHorizon = XaiverMachinistResourceLedger.Project(initial,
            Array.Empty<XaiverMachinistResourceEvent>(), t0.AddSeconds(-1));
        Assert(!pastHorizon.Success &&
               pastHorizon.RejectionStatus == XaiverResourceUpdateStatus.RejectedStaleTimestamp,
            "Projection accepted a horizon before its starting observation.");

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
